<#
.SYNOPSIS
  The friction review and the table of named inventories: counts, by kind, the frictions in the coordinator's and the
  builders' records since the last release (-Inventory), prints the pilot's measures (-Pilot), files a spot fix only
  for a liability of the closed list (-Liability), prints the named inventories by moment (-Inventories), and holds
  the tables in form (-Check).

.DESCRIPTION
  The maintainer, 2026-12-26: regular inventories of the coordinator's and the builders' conversations and logs, to
  learn from what went wrong and fold the lessons into the tools, at a moment that is not too frequent; a way to flag
  only the problems that are real liabilities for a spot fix; and each inventory named in one table that says when it
  is practised and what governs and enforces it. Reflection is a moment, not a mood: no moment, kind or verdict here
  is decided by a count or by time elapsed.

  Its two tables:
    docs\axKit\frictions.json    the sources the review reads, the kinds of friction it counts (a closed list, each
                                 with how it is found: a rule of the closed list below over one source), the kinds
                                 not counted with why, and the liabilities, the only problems that may be spot-fixed
                                 between moments.
    docs\axKit\inventories.json  the named inventories: each with its moment (session-start, unit-hand-back,
                                 pilot-round, release, phase-close, major-start), what it reads, its tool, the
                                 documents that govern it and what enforces it.
  And it reads, never writes, docs\axKit\scores.json (the pilot's scores, tools\scores.ps1's table: -Pilot takes its
  server steps, -Check holds it) and docs\axKit\dev-mcp.json (the development MCP's tools, for the tools never called).

  -Inventory [-Since <ISO date>] [-Moment <moment>]
      Reads every source of frictions.json and prints a page: the sources read (a source that is not there, or gh
      absent or offline, is one line and skipped), then each kind in the table's order with its count, its count by
      source, and up to three examples, the newest, each with its source, its date and an excerpt of at most 120
      characters; under each kind with entries, the line for its verdict at the moment (a tool, a check, a table row,
      or dropped with its reason); then, apart and not counted, each tool of dev-mcp.json, by server, that no line of
      the usage log called in the span. The same page is written to the folder frictions of the notes folder of the
      management repository beside this one (tools\work-folders.ps1, Get-NotesFolder), as
      <moment>-<yyyyMMdd-HHmmss>.md; where that repository is not beside this one, one line says so. -Since is the
      first moment counted; without it, the date of the newest tag v* of the repository (the last release), and
      everything when there is none. -Moment (phase-close by default) must be a moment of inventories.json whose
      row runs this script.
      The transcripts are JSON lines, read as data and never followed. Only the kind, the source's id, the date and
      an excerpt are printed, and every excerpt is cleaned first: the profile folder, any path into a Windows account
      (with backslashes, forward slashes, as Git Bash and WSL spell it), the account's, the computer's and the
      domain's names, e-mail addresses, GitHub tokens, anything shaped like a key or token (a run of 32 letters,
      digits and marks holding both a letter and a digit, an sk- or AKIA key) and private keys are replaced; every
      character past ASCII becomes "?".
      The rules of a find: result-text, error-then-same-tool, call-input (transcripts); record-field,
      number-above-zero (the records: the log of times, the hand-back records and counts, the record of brings, the
      development MCP's usage log, the contributors' flags); github-failure (gh run list --status failure --created
      >=<since>, read only, at most the newest 1000, said on the page when reached).
  -Pilot [-Since <ISO date>]
      Prints the pilot's measures and writes nothing: the share of each contributor's steps (scores.json's
      serverSteps) done through the development server's tools, a step done when its tool was called for the unit;
      the failures by tool (a call whose exit code is not 0); the flags by kind, and each kind flagged by more than one
      agent with each agent's words, cleaned as every excerpt is; the tools never called; and the hand-backs per unit
      (its hand_back calls and the one that held, its record's last verdict, whether it was brought); and last, "## By
      round": one line a round, the lowest first (units, first tries, flags and refused tries per unit, the readers'
      readings, the backlog opened and settled; a unit's round from its unit file, else its worktree contrib-r<N>-...,
      else the line "No round"), then one line of stability by the block stability of scores.json. -Since as for
      -Inventory, the newest release tag without it.
  -Liability -Kind <liability id> -Words <one line>
      Refused (exit 1) when the kind is not a liability of frictions.json, with the list: the one way to a spot fix
      between moments; otherwise prints the tools\item.ps1 new line the coordinator files. Nothing is written.
  -Inventories
      Prints the table of named inventories by moment, in the table's order.
  -Check
      Holds both tables in form, one line a fault: frictions.json (ids, every find's source and rule, its pattern
      read, its field, every source feeding a kind, no moments of its own) and inventories.json (every moment with a
      row, every tool a script of the repository or "unbuilt" with its item, every document and its heading, id or key
      there, every enforcer there: a test class, a script, a hook's file and the words it must hold, a row of the
      guard, or "unheld" with its item; and each script of a row's alsoTools), scores.json (every kind of the closed
      list tools\scores.ps1 earns once and no other, its points a whole number and its why there, every flag kind
      save related a kind of frictions.json, every server step a tool of the development server of dev-mcp.json,
      every retired line
      naming its unit, a flag kind and what retired it), no key in any of them named like a count or a time, and every
      item named found open in the priorities list beside this repository (read only; where that list is not beside
      it, one line says the titles were not checked). The last line gives the counts. Nothing is written.

  -Check also holds docs\axKit\health.json (every key there; sigma, window, trendZ and minimumRounds numbers above 0;
  each indicator's chart one of p, u, c, individuals, its good up or down, its source one of rounds, pushes, usage-log,
  coordinator-faults, and its why said; and its methods: cusum, kalman, return, ews and queue, each there once, with
  what it watches and what a reading means said and its parameters numbers above 0).

  For this script's tests: -Table, -InventoryTable, -ScoreTable and -HealthTable name other tables; -From <folder> reads every
  source from a folder of the same shape (projects\ for the transcripts, a session's *.jsonl at its top and its agents
  under <session>\subagents; times.jsonl; hand-back\ with refusals\; axkit-brought.json; gh-runs.json, what gh
  prints, in place of gh; usage-dev-mcp.jsonl; reports\ with the flags' *.frictions.jsonl); -Notes names the folder
  the page is written to; -Lists names the priorities list.

  Exit code 0; 1 when -Check finds a fault or -Liability refuses; 2 on a usage error. Windows PowerShell 5.1, ASCII.

.EXAMPLE
  .\tools\frictions.ps1 -Inventory
  .\tools\frictions.ps1 -Inventory -Since 2026-12-24 -Moment pilot-round
  .\tools\frictions.ps1 -Pilot -Since 2026-12-27
  .\tools\frictions.ps1 -Liability -Kind main-red -Words 'the build of main fails in NotesTests'
  .\tools\frictions.ps1 -Inventories
  .\tools\frictions.ps1 -Check

.ROLE
  Group: coordinator
  For: coordinator, scripts
  Why: it reads the coordinator's and the builders' records at a phase's close, and files a spot fix
  Example: .\tools\frictions.ps1 -Inventories
#>
[CmdletBinding()]
param(
    [switch]$Inventory,
    [switch]$Pilot,
    [string]$Since = '',
    [string]$Moment = 'phase-close',
    [switch]$Liability,
    [string]$Kind = '',
    [string]$Words = '',
    [switch]$Inventories,
    [switch]$Check,
    [string]$Table = '',
    [string]$InventoryTable = '',
    [string]$ScoreTable = '',
    [string]$HealthTable = '',
    [string]$From = '',
    [string]$Notes = '',
    [string]$Lists = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')
. (Join-Path $PSScriptRoot 'siblings.ps1')
. (Join-Path $PSScriptRoot 'work-folders.ps1')
. (Join-Path $PSScriptRoot 'time-log.ps1')
. (Join-Path $PSScriptRoot 'hand-back-record.ps1')
. (Join-Path $PSScriptRoot 'bring-record.ps1')
. (Join-Path $PSScriptRoot 'items.ps1')
. (Join-Path $PSScriptRoot 'pilot-records.ps1')

$frictionsFile = if ($Table) { $Table } else { Join-Path $root 'docs\axKit\frictions.json' }
$inventoriesFile = if ($InventoryTable) { $InventoryTable } else { Join-Path $root 'docs\axKit\inventories.json' }
$scoresFile = if ($ScoreTable) { $ScoreTable } else { Join-Path $root 'docs\axKit\scores.json' }
$healthFile = if ($HealthTable) { $HealthTable } else { Join-Path $root 'docs\axKit\health.json' }
$devMcpFile = Join-Path $root 'docs\axKit\dev-mcp.json'
$invariant = [Globalization.CultureInfo]::InvariantCulture

# The closed lists this script knows: what a source reads, the rules of a find, the kinds of an enforcer, and the
# keys no table may have (a moment or a kind decided by a count or by time elapsed).
$readers = @('transcripts-top', 'transcripts-subagents', 'time-log', 'hand-back-records', 'hand-back-refusals', 'bring-record', 'usage-log', 'contributor-flags', 'github', 'none')
$transcriptReaders = @('transcripts-top', 'transcripts-subagents')
$recordReaders = @('time-log', 'hand-back-records', 'hand-back-refusals', 'bring-record', 'usage-log', 'contributor-flags')
$transcriptRules = @('result-text', 'error-then-same-tool', 'call-input')
$recordRules = @('record-field', 'number-above-zero')
$allRules = $transcriptRules + $recordRules + @('github-failure')
$dateFields = @{ 'time-log' = 'started'; 'hand-back-records' = 'at'; 'hand-back-refusals' = 'at'; 'bring-record' = 'time'; 'usage-log' = 'time'; 'contributor-flags' = 'time'; 'github' = 'createdAt' }
# The kinds of docs\axKit\scores.json, the closed list tools\scores.ps1 earns, one a branch of its Get-UnitEvents
# (ScoresScriptTests holds that the fixtures earn every kind of the real table).
$scoreKinds = @(Get-ScoreKinds)
$enforcerKinds = @('test', 'script', 'hook', 'guard-row', 'unheld')
$timeKeys = @('every', 'count', 'days', 'hours', 'minutes', 'interval', 'threshold', 'after', 'limit', 'frequency')
$idPattern = '^[a-z][a-z0-9]*(-[a-z0-9]+)*$'

function Read-Table([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $null }
    return ([IO.File]::ReadAllText($Path, [Text.Encoding]::UTF8) | ConvertFrom-Json)
}

# ---- the excerpt: cleaned of everything personal, at most 120 characters of ASCII ----

$knownFolders = @(
    [pscustomobject]@{ Path = ([string](Get-CheckoutFolder)).Replace('/', '\').TrimEnd('\'); Shown = '<repo>' },
    [pscustomobject]@{ Path = (Split-Path -Parent ([string](Get-CheckoutFolder)).Replace('/', '\')).TrimEnd('\'); Shown = '..' },
    [pscustomobject]@{ Path = ([IO.Path]::GetTempPath()).TrimEnd('\'); Shown = '%TEMP%' },
    [pscustomobject]@{ Path = (Get-Text $env:USERPROFILE).TrimEnd('\'); Shown = '%USERPROFILE%' }
) | Where-Object { $_.Path.Length -ge 4 }
$plainNames = @(@($env:USERNAME, $env:COMPUTERNAME, $env:USERDOMAIN) | Where-Object { (Get-Text $_).Length -ge 3 } | ForEach-Object { Get-Text $_ })

function ConvertTo-Clean([string]$Text) {
    # Only the start is ever shown: a long result is cut first, so that the patterns below read a few lines, not a file.
    $clean = $Text
    if ($clean.Length -gt 1000) { $clean = $clean.Substring(0, 1000) }
    $keyAt = [regex]::Match($clean, '-----BEGIN [A-Z ]*PRIVATE KEY-----')
    if ($keyAt.Success) { $clean = $clean.Substring(0, $keyAt.Index) + '<private key>' }
    # The checkout and the temporary folder first, so that a path reads short; then the profile, in each spelling.
    foreach ($known in $knownFolders) {
        foreach ($spelling in @($known.Path, $known.Path.Replace('\', '\\'), $known.Path.Replace('\', '/'))) {
            $clean = [regex]::Replace($clean, [regex]::Escape($spelling) + '(?![A-Za-z0-9_.-])', $known.Shown, 'IgnoreCase')
        }
    }
    $clean = [regex]::Replace($clean, '(?i)\b[a-z]:(\\\\|\\|/)+users(\\\\|\\|/)+[^\\/\s"''<>|:*?]+', 'C:\Users\<user>')
    $clean = [regex]::Replace($clean, '(?i)(/mnt)?/[a-z]/users/[^/\s"''<>|:*?]+', '/c/Users/<user>')
    $clean = [regex]::Replace($clean, '(?i)/home/[^/\s"''<>|:*?]+', '/home/<user>')
    $clean = [regex]::Replace($clean, '[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}', '<email>')
    $clean = [regex]::Replace($clean, '\b(ghp|gho|ghu|ghs|ghr)_[A-Za-z0-9]{20,}|\bgithub_pat_[A-Za-z0-9_]{20,}', '<token>')
    $clean = [regex]::Replace($clean, '\bsk-[A-Za-z0-9_-]{16,}|\bAKIA[0-9A-Z]{16}\b', '<token>')
    $clean = [regex]::Replace($clean, '(?<![A-Za-z0-9_-])(?=[A-Za-z0-9_-]*[0-9])(?=[A-Za-z0-9_-]*[A-Za-z])[A-Za-z0-9_-]{32,}', '<token>')
    foreach ($name in $plainNames) {
        $clean = [regex]::Replace($clean, '\b' + [regex]::Escape($name) + '\b', '<name>', 'IgnoreCase')
    }
    $clean = [regex]::Replace($clean, '\s+', ' ').Trim()
    $clean = [regex]::Replace($clean, '[^\x20-\x7E]', '?')
    if ($clean.Length -gt 120) { $clean = $clean.Substring(0, 117) + '...' }
    return $clean
}

# ---- -Check ----

function Test-TimeKeys($Node, [string]$Where, $Faults) {
    if ($null -eq $Node) { return }
    if ($Node -is [array]) { foreach ($one in $Node) { Test-TimeKeys $one $Where $Faults }; return }
    if ($Node -isnot [pscustomobject]) { return }
    foreach ($property in $Node.PSObject.Properties) {
        if ($timeKeys -icontains $property.Name) { $Faults.Add("${Where}: the key ""$($property.Name)"" decides by a count or by time; a moment is named, never counted.") }
        Test-TimeKeys $property.Value $Where $Faults
    }
}

function Test-Ids($Rows, [string]$What, $Faults) {
    $seen = @{}
    foreach ($row in @($Rows)) {
        $id = Get-Text $row.id
        if ($id -notmatch $idPattern) { $Faults.Add("${What}: the id ""$id"" is not lower-case words joined by hyphens."); continue }
        if ($seen.ContainsKey($id)) { $Faults.Add("${What}: the id $id is written twice.") }
        $seen[$id] = $true
    }
}

function Test-Frictions($Data, $Faults) {
    $where = 'docs/axKit/frictions.json'
    if ($null -eq $Data) { $Faults.Add("${where}: not there or does not read."); return }
    if ($Data.PSObject.Properties['moments']) { $Faults.Add("${where}: has moments of its own; the moments are rows of docs/axKit/inventories.json.") }
    foreach ($part in @('sources', 'kinds', 'liabilities')) {
        if (@($Data.$part | Where-Object { $null -ne $_ }).Count -eq 0) { $Faults.Add("${where}: $part is missing or empty.") }
    }
    Test-TimeKeys $Data $where $Faults
    Test-Ids $Data.sources "$where sources" $Faults
    Test-Ids $Data.kinds "$where kinds" $Faults
    Test-Ids $Data.liabilities "$where liabilities" $Faults
    Test-Ids $Data.notCounted "$where notCounted" $Faults
    $sourceReads = @{}
    foreach ($source in @($Data.sources)) {
        $id = Get-Text $source.id
        $read = Get-Text $source.reads
        if ($readers -notcontains $read) { $Faults.Add("${where}: the source $id reads ""$read"", which is not one of: $($readers -join ', ').") }
        if (-not (Get-Text $source.what) -or -not (Get-Text $source.how)) { $Faults.Add("${where}: the source $id says what it is and how it is read.") }
        if ($read -eq 'none' -and (-not (Get-Text $source.record) -or -not (Get-Text $source.proposal))) { $Faults.Add("${where}: the source $id, read from nothing, says its record and its proposal.") }
        $sourceReads[$id] = $read
    }
    $used = @{}
    foreach ($row in @($Data.kinds)) {
        $id = Get-Text $row.id
        if (-not (Get-Text $row.sentence)) { $Faults.Add("${where}: the kind $id has no sentence.") }
        if (@($row.found | Where-Object { $null -ne $_ }).Count -eq 0) { $Faults.Add("${where}: the kind $id says nowhere how it is found.") }
        foreach ($find in @($row.found | Where-Object { $null -ne $_ })) {
            $source = Get-Text $find.source
            $rule = Get-Text $find.rule
            $at = "${where}: the kind $id, a find in $source"
            if (-not $sourceReads.ContainsKey($source)) { $Faults.Add("${at}: no source of the table has that id."); continue }
            $read = $sourceReads[$source]
            $used[$source] = $true
            if ($read -eq 'none') { $Faults.Add("${at}: that source is read from nothing.") }
            if ($allRules -notcontains $rule) { $Faults.Add("${at}: the rule ""$rule"" is not one of: $($allRules -join ', ')."); continue }
            if ($transcriptRules -contains $rule -and $transcriptReaders -notcontains $read) { $Faults.Add("${at}: the rule $rule reads a transcript, and the source does not.") }
            if ($recordRules -contains $rule -and $recordReaders -notcontains $read) { $Faults.Add("${at}: the rule $rule reads a record, and the source does not.") }
            if ($rule -eq 'github-failure' -and $read -ne 'github') { $Faults.Add("${at}: the rule github-failure reads GitHub's runs, and the source does not.") }
            if (@('result-text', 'call-input', 'record-field') -contains $rule) {
                $pattern = [string]$find.pattern
                if (-not $pattern) { $Faults.Add("${at}: the rule $rule needs a pattern.") }
                else { try { [void][regex]::new($pattern) } catch { $Faults.Add("${at}: the pattern does not read: $($_.Exception.InnerException.Message)") } }
            }
            if (@('call-input', 'record-field', 'number-above-zero') -contains $rule -and -not (Get-Text $find.field)) { $Faults.Add("${at}: the rule $rule needs a field.") }
        }
    }
    foreach ($source in @($Data.sources)) {
        $id = Get-Text $source.id
        if ((Get-Text $source.reads) -ne 'none' -and -not $used.ContainsKey($id)) { $Faults.Add("${where}: the source $id feeds no kind.") }
    }
    foreach ($row in @($Data.liabilities)) { if (-not (Get-Text $row.sentence)) { $Faults.Add("${where}: the liability $(Get-Text $row.id) has no sentence.") } }
    foreach ($row in @($Data.notCounted)) { if (-not (Get-Text $row.why)) { $Faults.Add("${where}: the kind not counted $(Get-Text $row.id) says why.") } }
}

# Whether a document holds its section: a heading of a markdown file, an id or a key of a JSON file, the words in another.
function Test-Section([string]$Path, [string]$Section) {
    $text = [IO.File]::ReadAllText($Path)
    if ($Path -like '*.md') {
        foreach ($line in ($text -split '\r?\n')) {
            if ($line -match '^#+\s' -and $line.IndexOf($Section, [StringComparison]::OrdinalIgnoreCase) -ge 0) { return $true }
        }
        return $false
    }
    if ($Path -like '*.json') {
        $quoted = [regex]::Escape('"' + $Section + '"')
        return ($text -match ('"id"\s*:\s*' + $quoted) -or $text -match ($quoted + '\s*:'))
    }
    return ($text.IndexOf($Section, [StringComparison]::OrdinalIgnoreCase) -ge 0)
}

function Test-RepositoryPath([string]$Relative) {
    if (-not $Relative -or [IO.Path]::IsPathRooted($Relative) -or $Relative.Contains('..')) { return $false }
    return (Test-Path -LiteralPath (Join-Path $root ($Relative -replace '/', '\')) -PathType Leaf)
}

function Test-Inventories($Data, $Faults, $Titles) {
    $where = 'docs/axKit/inventories.json'
    if ($null -eq $Data) { $Faults.Add("${where}: not there or does not read."); return }
    foreach ($part in @('moments', 'inventories')) {
        if (@($Data.$part | Where-Object { $null -ne $_ }).Count -eq 0) { $Faults.Add("${where}: $part is missing or empty.") }
    }
    Test-TimeKeys $Data $where $Faults
    Test-Ids $Data.moments "$where moments" $Faults
    Test-Ids $Data.inventories "$where inventories" $Faults
    $momentIds = @(@($Data.moments) | ForEach-Object { Get-Text $_.id })
    foreach ($one in @($Data.moments)) { if (-not (Get-Text $one.sentence)) { $Faults.Add("${where}: the moment $(Get-Text $one.id) has no sentence.") } }
    $guardRows = $null
    foreach ($row in @($Data.inventories)) {
        $id = Get-Text $row.id
        $at = "${where}: the inventory $id"
        if (-not (Get-Text $row.name) -or -not (Get-Text $row.reads)) { $Faults.Add("${at}: says its name and what it reads.") }
        if ($momentIds -notcontains (Get-Text $row.moment)) { $Faults.Add("${at}: its moment ""$(Get-Text $row.moment)"" is not one of the table's moments.") }
        $tool = Get-Text $row.tool
        if ($tool -eq 'unbuilt') {
            if (-not (Get-Text $row.item)) { $Faults.Add("${at}: an unbuilt tool names its open item.") } else { $Titles.Add([pscustomobject]@{ At = $at; Title = (Get-Text $row.item) }) }
        } elseif (-not (Test-RepositoryPath (($tool -split '\s+')[0]))) { $Faults.Add("${at}: its tool $tool is no script of the repository (or ""unbuilt"" with its item).") }
        foreach ($also in @($row.alsoTools | Where-Object { $null -ne $_ })) {
            $alsoTool = Get-Text $also
            if (-not (Test-RepositoryPath (($alsoTool -split '\s+')[0]))) { $Faults.Add("${at}: its tool $alsoTool is no script of the repository.") }
        }
        if (@($row.governs | Where-Object { $null -ne $_ }).Count -eq 0) { $Faults.Add("${at}: names no document that governs it.") }
        foreach ($document in @($row.governs | Where-Object { $null -ne $_ })) {
            $file = Get-Text $document.file
            $section = Get-Text $document.section
            if (-not (Test-RepositoryPath $file)) { $Faults.Add("${at}: the document $file is not in the repository."); continue }
            if (-not $section -or -not (Test-Section (Join-Path $root ($file -replace '/', '\')) $section)) { $Faults.Add("${at}: $file has no heading, id or key ""$section"".") }
        }
        $enforcer = $row.enforced
        $enforcerKind = if ($null -ne $enforcer) { Get-Text $enforcer.kind } else { '' }
        if ($enforcerKinds -notcontains $enforcerKind) { $Faults.Add("${at}: what enforces it is one of: $($enforcerKinds -join ', ')."); continue }
        $holder = Get-Text $enforcer.holder
        if ($enforcerKind -ne 'unheld' -and -not (Get-Text $enforcer.how)) { $Faults.Add("${at}: says how $holder enforces it.") }
        switch ($enforcerKind) {
            'unheld' {
                if (-not (Get-Text $enforcer.item)) { $Faults.Add("${at}: unheld, and names no open item (care is never a holder).") }
                else { $Titles.Add([pscustomobject]@{ At = $at; Title = (Get-Text $enforcer.item) }) }
            }
            'test' {
                $classes = @(Get-ChildItem -LiteralPath (Join-Path $root 'tests') -Recurse -File -Filter "$holder.cs" | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
                if (-not $holder -or $classes.Count -eq 0) { $Faults.Add("${at}: no test class $holder under tests.") }
            }
            'guard-row' {
                if ($null -eq $guardRows) { $guardRows = @(@((Read-Table (Join-Path $root 'tools\hooks\claude-guard.json')).rows) | ForEach-Object { Get-Text $_.id }) }
                if ($guardRows -notcontains $holder) { $Faults.Add("${at}: the guard has no row $holder.") }
            }
            default {
                if (-not (Test-RepositoryPath $holder)) { $Faults.Add("${at}: its enforcer $holder is not in the repository."); break }
                $words = Get-Text $enforcer.contains
                if ($words -and ([IO.File]::ReadAllText((Join-Path $root ($holder -replace '/', '\')))).IndexOf($words, [StringComparison]::OrdinalIgnoreCase) -lt 0) {
                    $Faults.Add("${at}: $holder does not hold ""$words"".")
                }
            }
        }
    }
    foreach ($one in $momentIds) {
        if (@(@($Data.inventories) | Where-Object { (Get-Text $_.moment) -eq $one }).Count -eq 0) { $Faults.Add("${where}: the moment $one has no inventory.") }
    }
}

# The tools of one server of docs\axKit\dev-mcp.json, in the table's order; none when the table does not read.
function Get-ServerTools([string]$Server) {
    $data = $null
    try { $data = Read-Table $devMcpFile } catch { return @() }
    if ($null -eq $data -or $null -eq $data.servers -or -not $data.servers.PSObject.Properties[$Server]) { return @() }
    return @(@($data.servers.$Server.tools) | ForEach-Object { Get-Text $_.name } | Where-Object { $_ })
}

function Test-WholeNumber($Value) {
    return ($Value -is [int] -or $Value -is [long])
}

function Test-Scores($Data, $FrictionKinds, $Faults) {
    $where = 'docs/axKit/scores.json'
    if ($null -eq $Data) { $Faults.Add("${where}: not there or does not read."); return }
    if (-not (Get-Text $Data.about)) { $Faults.Add("${where}: says in its about what the scores are for, and that they judge no model.") }
    foreach ($part in @('kinds', 'flagKinds', 'serverSteps')) {
        if (@($Data.$part | Where-Object { $null -ne $_ }).Count -eq 0) { $Faults.Add("${where}: $part is missing or empty.") }
    }
    Test-TimeKeys $Data $where $Faults
    Test-Ids $Data.kinds "$where kinds" $Faults
    Test-Ids $Data.notScored "$where notScored" $Faults
    $ids = @(@($Data.kinds) | Where-Object { $null -ne $_ } | ForEach-Object { Get-Text $_.id })
    foreach ($scoreKind in $scoreKinds) {
        if ($ids -notcontains $scoreKind) { $Faults.Add("${where}: the kind $scoreKind, which tools/scores.ps1 earns, is missing.") }
    }
    foreach ($row in @($Data.kinds | Where-Object { $null -ne $_ })) {
        $id = Get-Text $row.id
        if ($scoreKinds -notcontains $id) { $Faults.Add("${where}: the kind $id is none that tools/scores.ps1 earns; the kinds are a closed list: $($scoreKinds -join ', ').") }
        if (-not (Test-WholeNumber $row.points)) { $Faults.Add("${where}: the kind ${id}: its points are a whole number.") }
        if (-not (Get-Text $row.why)) { $Faults.Add("${where}: the kind $id says why it earns its points.") }
    }
    $flagKinds = @(Get-FlagKinds $Data)
    foreach ($flagKind in $flagKinds) {
        # related is a note on the plan and no friction: the review has no kind for it.
        if ($flagKind -cne 'related' -and $FrictionKinds -notcontains $flagKind) { $Faults.Add("${where}: the flag kind $flagKind is no kind of docs/axKit/frictions.json.") }
    }
    $devTools = @(Get-ServerTools 'dev')
    foreach ($step in @($Data.serverSteps | Where-Object { $null -ne $_ })) {
        $tool = Get-Text $step.tool
        if ($devTools -notcontains $tool) { $Faults.Add("${where}: the server step $tool is no tool of the development server of docs/axKit/dev-mcp.json.") }
        if (-not (Get-Text $step.step)) { $Faults.Add("${where}: the server step $tool says what step it is.") }
    }
    foreach ($line in @($Data.retired | Where-Object { $null -ne $_ })) {
        $retiredUnit = Get-Text $line.unit
        $retiredKind = Get-Text $line.kind
        if (-not $retiredUnit) { $Faults.Add("${where}: a retired line names no unit.") }
        if ($flagKinds -notcontains $retiredKind) { $Faults.Add("${where}: a retired line of the unit $retiredUnit names the kind ""$retiredKind"", which is no kind of the flags: $($flagKinds -join ', ').") }
        if (-not (Get-Text $line.tool)) { $Faults.Add("${where}: a retired line of the unit $retiredUnit says what tool or check retired it.") }
    }
    $stability = $Data.stability
    if ($null -eq $stability) { $Faults.Add("${where}: has no block stability (the rule of the stable pilot: rounds, firstTryAtLeast, readerHighsAtMost, flagsPerUnitRising, backlogShrinking).") }
    else {
        foreach ($key in @('rounds', 'firstTryAtLeast', 'readerHighsAtMost', 'flagsPerUnitRising', 'backlogShrinking', 'about')) {
            if (-not $stability.PSObject.Properties[$key]) { $Faults.Add("${where}: the block stability has no key $key.") }
        }
        if ($stability.PSObject.Properties['rounds'] -and -not ((Test-WholeNumber $stability.rounds) -and $stability.rounds -ge 1)) { $Faults.Add("${where}: stability rounds is a whole number of at least 1.") }
        if ($stability.PSObject.Properties['firstTryAtLeast'] -and -not (($stability.firstTryAtLeast -is [int] -or $stability.firstTryAtLeast -is [long] -or $stability.firstTryAtLeast -is [double] -or $stability.firstTryAtLeast -is [decimal]) -and $stability.firstTryAtLeast -ge 0 -and $stability.firstTryAtLeast -le 1)) { $Faults.Add("${where}: stability firstTryAtLeast is a number from 0 to 1.") }
        if ($stability.PSObject.Properties['readerHighsAtMost'] -and -not ((Test-WholeNumber $stability.readerHighsAtMost) -and $stability.readerHighsAtMost -ge 0)) { $Faults.Add("${where}: stability readerHighsAtMost is a whole number of at least 0.") }
        foreach ($key in @('flagsPerUnitRising', 'backlogShrinking')) {
            if ($stability.PSObject.Properties[$key] -and $stability.$key -isnot [bool]) { $Faults.Add("${where}: stability $key is true or false.") }
        }
        if ($stability.PSObject.Properties['about'] -and -not (Get-Text $stability.about)) { $Faults.Add("${where}: stability says in its about how the line is worded.") }
    }
    foreach ($row in @($Data.notScored | Where-Object { $null -ne $_ })) { if (-not (Get-Text $row.why)) { $Faults.Add("${where}: the thing not scored $(Get-Text $row.id) says why.") } }
}

# docs\axKit\health.json: the indicators tools\health.ps1 -Swarm charts, held in form.
function Test-Health($Data, $Faults) {
    $where = 'docs/axKit/health.json'
    if ($null -eq $Data) { $Faults.Add("${where}: not there or does not read."); return }
    if (-not (Get-Text $Data.about)) { $Faults.Add("${where}: says in its about what the indicators are for.") }
    foreach ($key in @('sigma', 'window', 'trendZ', 'minimumRounds')) {
        $value = $Data.PSObject.Properties[$key]
        if ($null -eq $value) { $Faults.Add("${where}: has no key $key."); continue }
        if (-not (($value.Value -is [int] -or $value.Value -is [long] -or $value.Value -is [double] -or $value.Value -is [decimal]) -and $value.Value -gt 0)) { $Faults.Add("${where}: $key is a number above 0.") }
    }
    if (@($Data.indicators | Where-Object { $null -ne $_ }).Count -eq 0) { $Faults.Add("${where}: indicators is missing or empty."); return }
    Test-Ids $Data.indicators "$where indicators" $Faults
    foreach ($row in @($Data.indicators)) {
        $id = Get-Text $row.id
        if (-not (Get-Text $row.words)) { $Faults.Add("${where}: the indicator $id says in its words what it measures.") }
        if (@('p', 'u', 'c', 'individuals') -cnotcontains (Get-Text $row.chart)) { $Faults.Add("${where}: the indicator $id has the chart ""$(Get-Text $row.chart)"", which is none of p, u, c, individuals.") }
        if (@('up', 'down') -cnotcontains (Get-Text $row.good)) { $Faults.Add("${where}: the indicator $id has good ""$(Get-Text $row.good)"", which is up or down.") }
        if (@('rounds', 'pushes', 'usage-log', 'coordinator-faults') -cnotcontains (Get-Text $row.source)) { $Faults.Add("${where}: the indicator $id has the source ""$(Get-Text $row.source)"", which is none of rounds, pushes, usage-log, coordinator-faults.") }
        if (-not (Get-Text $row.why)) { $Faults.Add("${where}: the indicator $id says why it is watched.") }
    }
    # The methods: each of the five there once, with what it watches, what a reading means and its parameters.
    $methods = @($Data.methods | Where-Object { $null -ne $_ })
    if ($methods.Count -eq 0) { $Faults.Add("${where}: methods is missing or empty."); return }
    Test-Ids $Data.methods "$where methods" $Faults
    foreach ($required in @('cusum', 'kalman', 'return', 'ews', 'queue')) {
        $count = @($methods | Where-Object { (Get-Text $_.id) -ceq $required }).Count
        if ($count -ne 1) { $Faults.Add("${where}: the method $required is there $count times, not once.") }
    }
    foreach ($row in $methods) {
        $id = Get-Text $row.id
        if (-not (Get-Text $row.watches)) { $Faults.Add("${where}: the method $id says what it watches.") }
        if (-not (Get-Text $row.reading)) { $Faults.Add("${where}: the method $id says what a reading means.") }
        $parameters = $row.parameters
        if ($null -eq $parameters -or @($parameters.PSObject.Properties).Count -eq 0) { $Faults.Add("${where}: the method $id has no parameters."); continue }
        foreach ($property in $parameters.PSObject.Properties) {
            $number = $property.Value
            if (-not (($number -is [int] -or $number -is [long] -or $number -is [double] -or $number -is [decimal]) -and $number -gt 0)) { $Faults.Add("${where}: the method $id has the parameter $($property.Name), which is a number above 0.") }
        }
    }
}

function Invoke-Check {
    $faults = New-Object System.Collections.Generic.List[string]
    $frictionsData = $null
    $inventoriesData = $null
    $scoresData = $null
    $healthData = $null
    try { $healthData = Read-Table $healthFile } catch { $faults.Add("docs/axKit/health.json does not read: $($_.Exception.Message)") }
    try { $frictionsData = Read-Table $frictionsFile } catch { $faults.Add("docs/axKit/frictions.json does not read: $($_.Exception.Message)") }
    try { $inventoriesData = Read-Table $inventoriesFile } catch { $faults.Add("docs/axKit/inventories.json does not read: $($_.Exception.Message)") }
    try { $scoresData = Read-Table $scoresFile } catch { $faults.Add("docs/axKit/scores.json does not read: $($_.Exception.Message)") }
    if ($faults.Count -eq 0) {
        Test-Frictions $frictionsData $faults
        $titles = New-Object System.Collections.Generic.List[object]
        Test-Inventories $inventoriesData $faults $titles
        $frictionKinds = @()
        if ($null -ne $frictionsData) { $frictionKinds = @(@($frictionsData.kinds) | Where-Object { $null -ne $_ } | ForEach-Object { Get-Text $_.id }) }
        Test-Scores $scoresData $frictionKinds $faults
        Test-Health $healthData $faults
        $folder = if ($Lists) { $Lists } else { Join-Path (Get-BesideFolder 'axkit-management') 'priorities' }
        if (-not (Test-Path -LiteralPath $folder -PathType Container)) {
            Write-Output 'Item titles not checked: the priorities list is not beside this repository.'
        } elseif ($titles.Count -gt 0) {
            $items = @(Get-ListItems $folder)
            foreach ($named in $titles) {
                $found = @(Find-ListItems $items $named.Title)
                if ($found.Count -eq 0) { $faults.Add("$($named.At): no item of the priorities list holds ""$($named.Title)"".") }
                elseif (@($found | Where-Object { -not [bool](Get-ItemValue $_.Document 'Done') }).Count -eq 0) { $faults.Add("$($named.At): its item ""$($named.Title)"" is done: say what builds or holds it now.") }
            }
        }
    }
    foreach ($fault in $faults) { Write-Output $fault }
    if ($faults.Count -gt 0) {
        Write-Output "frictions: $($faults.Count) fault(s) in the tables."
        exit 1
    }
    $kindCount = @($frictionsData.kinds).Count
    $sourceCount = @($frictionsData.sources).Count
    $liabilityCount = @($frictionsData.liabilities).Count
    $rowCount = @($inventoriesData.inventories).Count
    $momentCount = @($inventoriesData.moments).Count
    Write-Output "Scores: $(@($scoresData.kinds).Count) kinds, $(@($scoresData.serverSteps).Count) server steps, $(@($scoresData.retired | Where-Object { $null -ne $_ }).Count) flag(s) retired (docs/axKit/scores.json)."
    Write-Output "frictions: the tables hold: $kindCount kinds from $sourceCount sources, $liabilityCount liabilities; $rowCount inventories at $momentCount moments."
    exit 0
}

# ---- -Inventories ----

function Show-Inventories {
    $data = Read-Table $inventoriesFile
    if ($null -eq $data) { Write-Output 'docs/axKit/inventories.json is not there.'; exit 2 }
    Write-Output '# The named inventories, by moment'
    Write-Output ''
    Write-Output 'Printed by tools/frictions.ps1 -Inventories from docs/axKit/inventories.json.'
    foreach ($one in @($data.moments)) {
        Write-Output ''
        Write-Output "## $(Get-Text $one.id): $(Get-Text $one.sentence)"
        Write-Output ''
        foreach ($row in @(@($data.inventories) | Where-Object { (Get-Text $_.moment) -eq (Get-Text $one.id) })) {
            $tool = Get-Text $row.tool
            if ($tool -eq 'unbuilt') { $tool = "unbuilt, its item: $(Get-Text $row.item)" }
            $alsoTools = @(@($row.alsoTools) | Where-Object { $null -ne $_ } | ForEach-Object { Get-Text $_ })
            if ($alsoTools.Count -gt 0) { $tool += ", with $($alsoTools -join ' and ')" }
            $documents = @(@($row.governs) | ForEach-Object { "$(Get-Text $_.file) ($(Get-Text $_.section))" }) -join ', '
            $enforcer = $row.enforced
            $held = if ((Get-Text $enforcer.kind) -eq 'unheld') { "Unheld, its item: $(Get-Text $enforcer.item)" } else { "Enforced by $(Get-Text $enforcer.holder): $(Get-Text $enforcer.how)" }
            Write-Output "- $(Get-Text $row.name) ($(Get-Text $row.id)). Tool: $tool. Reads: $(Get-Text $row.reads). Governed by $documents. $held."
        }
    }
    exit 0
}

# ---- -Liability ----

function Invoke-Liability {
    if (-not $Kind -or -not (Get-Text $Words)) { Write-Output 'frictions: -Liability needs -Kind <liability id> and -Words <one line>.'; exit 2 }
    if ($Words -match '[\r\n]') { Write-Output 'frictions: -Words is one line.'; exit 2 }
    $data = Read-Table $frictionsFile
    if ($null -eq $data) { Write-Output 'docs/axKit/frictions.json is not there.'; exit 2 }
    $known = @(@($data.liabilities) | ForEach-Object { Get-Text $_.id })
    $match = @(@($data.liabilities) | Where-Object { (Get-Text $_.id) -ceq $Kind })
    if ($match.Count -eq 0) {
        Write-Output "Refused: $Kind is not a liability of docs/axKit/frictions.json. Only these are spot-fixed between moments: $($known -join ', '). Everything else waits for the next moment's friction review (tools\frictions.ps1 -Inventories says when)."
        exit 1
    }
    $sentence = Get-Text $match[0].sentence
    $line = (Get-Text $Words).Replace("'", "''")
    Write-Output "Liability ${Kind}: $sentence"
    Write-Output 'The item line to file:'
    Write-Output (".\tools\item.ps1 new -Title 'Liability, ${Kind}: $line' -App axKit -Priority High -Where 'docs/axKit/frictions.json, the liability $Kind' -Notes 'A spot fix between moments, for the liability ${Kind}: " + $sentence.Replace("'", "''") + "'")
    exit 0
}

# ---- -Inventory ----

# The text of a tool result: a string, or the text parts of a list.
function Get-ResultText($Content) {
    if ($Content -is [string]) { return $Content }
    $parts = @()
    foreach ($part in @($Content)) { $text = Get-Value $part 'text'; if ($text) { $parts += [string]$text } }
    return ($parts -join ' ')
}

# The main value of a call's input and its first word: a command's first word, else the value itself.
function Get-CallMain($InputData) {
    foreach ($name in @('command', 'file_path', 'notebook_path', 'path', 'pattern', 'query', 'url', 'prompt')) {
        $value = Get-Value $InputData $name
        if ($null -ne $value -and "$value".Trim()) { return "$value" }
    }
    return ''
}

function New-Entry([string]$KindId, [string]$Source, $Stamp, [string]$Excerpt) {
    $key = if ($null -ne $Stamp) { $Stamp.UtcDateTime.ToString('yyyy-MM-ddTHH:mm:ss.fff', $invariant) } else { '0000' }
    $shown = if ($null -ne $Stamp) { $Stamp.ToString('yyyy-MM-dd', $invariant) } else { 'no date' }
    return [pscustomobject]@{ Kind = $KindId; Source = $Source; Key = $key; Date = $shown; Excerpt = (ConvertTo-Clean $Excerpt) }
}

function Test-After($Stamp, $Cut) {
    if ($null -eq $Cut) { return $true }
    if ($null -eq $Stamp) { return $false }
    return ($Stamp -ge $Cut)
}

function Read-Transcript([string]$Path, [string]$Source, $Finds, $ResultPatterns, $Cut, $Found) {
    $reader = Get-Serializer
    $calls = New-Object System.Collections.Generic.List[object]
    $results = @{}
    foreach ($line in [IO.File]::ReadLines($Path)) {
        # Only the lines that hold a call, or a result marked as an error, are parsed (Claude Code writes compact JSON):
        # the results that went well are most of a transcript's bytes, and no find reads them.
        $holdsCall = $line.IndexOf('"type":"tool_use"', [StringComparison]::Ordinal) -ge 0
        $holdsError = $line.IndexOf('"tool_result"', [StringComparison]::Ordinal) -ge 0 -and $line.IndexOf('"is_error":true', [StringComparison]::Ordinal) -ge 0
        if (-not $holdsCall -and -not $holdsError) { continue }
        $record = $null
        try { $record = $reader.DeserializeObject($line) } catch { continue }
        $content = Get-Value (Get-Value $record 'message') 'content'
        if ($null -eq $content -or $content -is [string]) { continue }
        $stamp = ConvertTo-Moment ([string](Get-Value $record 'timestamp'))
        foreach ($part in @($content)) {
            $type = [string](Get-Value $part 'type')
            if ($type -eq 'tool_use') {
                $inputData = Get-Value $part 'input'
                $main = Get-CallMain $inputData
                $first = (($main.Trim() -split '\s+') | Select-Object -First 1)
                $calls.Add([pscustomobject]@{ Id = [string](Get-Value $part 'id'); Name = [string](Get-Value $part 'name'); Input = $inputData; Main = $main; First = [string]$first; Stamp = $stamp })
            } elseif ($type -eq 'tool_result') {
                $id = [string](Get-Value $part 'tool_use_id')
                if ($id -and -not $results.ContainsKey($id)) {
                    $results[$id] = [pscustomobject]@{ Error = ((Get-Value $part 'is_error') -eq $true); Text = (Get-ResultText (Get-Value $part 'content')); Stamp = $stamp }
                }
            }
        }
    }
    for ($at = 0; $at -lt $calls.Count; $at++) {
        $call = $calls[$at]
        $result = $null
        if ($call.Id -and $results.ContainsKey($call.Id)) { $result = $results[$call.Id] }
        $failed = ($null -ne $result -and $result.Error)
        $when = if ($null -ne $result -and $null -ne $result.Stamp) { $result.Stamp } else { $call.Stamp }
        if (-not (Test-After $when $Cut)) { continue }
        foreach ($find in $Finds) {
            switch ([string]$find.Rule) {
                'result-text' {
                    if (-not $failed) { break }
                    $hit = $find.Regex.Match($result.Text)
                    if (-not $hit.Success) { break }
                    $from = if ($hit.Groups['show'].Success) { $hit.Groups['show'].Index } else { $hit.Index }
                    $Found.Add((New-Entry $find.Kind $Source $when $result.Text.Substring($from)))
                }
                'call-input' {
                    if ($find.Tools.Count -gt 0 -and $find.Tools -notcontains $call.Name) { break }
                    if ($find.ErrorResult -and -not $failed) { break }
                    $value = Get-Value $call.Input $find.Field
                    if ($null -eq $value -or -not $find.Regex.IsMatch("$value")) { break }
                    $Found.Add((New-Entry $find.Kind $Source $when ("$($call.Name): $value")))
                }
                'error-then-same-tool' {
                    if (-not $failed) { break }
                    $known = $false
                    foreach ($pattern in $ResultPatterns) { if ($pattern.IsMatch($result.Text)) { $known = $true; break } }
                    if ($known) { break }
                    $next = $null
                    for ($later = $at + 1; $later -lt $calls.Count; $later++) { if ($calls[$later].Name -eq $call.Name) { $next = $calls[$later]; break } }
                    if ($null -eq $next -or $next.First -ne $call.First -or -not $call.First) { break }
                    $Found.Add((New-Entry $find.Kind $Source $when ("$($call.Name): $($result.Text)")))
                }
            }
        }
    }
}

# The entries of a record: each a dictionary with its date.
function Read-RecordEntries([string]$Reads, $Places, $Notes) {
    $entries = New-Object System.Collections.Generic.List[object]
    $documents = @()
    switch ($Reads) {
        'time-log' {
            $file = $Places['time-log']
            if (-not $file -or -not (Test-Path -LiteralPath $file -PathType Leaf)) { $Notes.Add('not there'); return $entries }
            $documents = @(Read-JsonLines $file)
        }
        'hand-back-records' {
            $folder = $Places['hand-back']
            if (-not (Test-Path -LiteralPath $folder -PathType Container)) { $Notes.Add('not there'); return $entries }
            foreach ($one in @(Get-ChildItem -LiteralPath $folder -Filter '*.json' -File)) { $documents += , (Read-JsonFile $one.FullName) }
        }
        'hand-back-refusals' {
            $folder = Join-Path $Places['hand-back'] 'refusals'
            if (-not (Test-Path -LiteralPath $folder -PathType Container)) { $Notes.Add('not there'); return $entries }
            foreach ($one in @(Get-ChildItem -LiteralPath $folder -Filter '*.json' -File)) { $documents += , (Read-JsonFile $one.FullName) }
        }
        'bring-record' {
            $file = $Places['bring-record']
            if (-not $file -or -not (Test-Path -LiteralPath $file -PathType Leaf)) { $Notes.Add('not there'); return $entries }
            $document = Read-JsonFile $file
            if ($null -eq $document) { $Notes.Add('does not read'); return $entries }
            $documents = @(Get-Value $document 'brought')
        }
        'usage-log' {
            $file = $Places['usage-log']
            if (-not $file -or -not (Test-Path -LiteralPath $file -PathType Leaf)) { $Notes.Add('not there'); return $entries }
            $documents = @(Read-JsonLines $file)
        }
        'contributor-flags' {
            $folder = $Places['reports']
            if (-not $folder -or -not (Test-Path -LiteralPath $folder -PathType Container)) { $Notes.Add('not there'); return $entries }
            foreach ($one in @(Sort-Ordinal @(Get-ChildItem -LiteralPath $folder -Filter '*.frictions.jsonl' -File) { $_.Name })) {
                $documents += @(Read-JsonLines $one.FullName)
            }
        }
    }
    foreach ($document in $documents) {
        if ($document -isnot [Collections.IDictionary]) { continue }
        $entries.Add([pscustomobject]@{ Data = $document; Stamp = (ConvertTo-Moment ([string](Get-Value $document $dateFields[$Reads]))) })
    }
    $Notes.Add("$($entries.Count) entries read")
    return $entries
}

function Get-Shown($Data, $Names, [string]$Field) {
    $all = @($Names) + @($Field) | Where-Object { $_ } | Select-Object -Unique
    return (@($all | ForEach-Object { "${_}: $(Get-Value $Data $_)" }) -join '; ')
}

function Read-GitHubRuns($Places, $Cut, $Notes) {
    $ErrorActionPreference = 'Continue'
    $reader = Get-Serializer
    $text = ''
    if ($Places['github']) {
        if (-not (Test-Path -LiteralPath $Places['github'] -PathType Leaf)) { $Notes.Add('skipped: no file of runs'); return @() }
        $text = [IO.File]::ReadAllText($Places['github'])
    } else {
        if ($null -eq (Get-Command gh -ErrorAction SilentlyContinue)) { $Notes.Add('skipped: gh is not on this computer'); return @() }
        $options = @('run', 'list', '--status', 'failure', '--limit', '1000', '--json', 'createdAt,displayTitle,headSha,workflowName,conclusion')
        if ($null -ne $Cut) { $options += @('--created', ('>=' + $Cut.ToString('yyyy-MM-dd', $invariant))) }
        Push-Location -LiteralPath $root
        try {
            # Outside call, program, gh: reads the repository's failed workflow runs from GitHub, read only.
            $text = (@(& gh @options 2>$null) -join "`n")
            $code = $LASTEXITCODE
        } finally { Pop-Location }
        if ($code -ne 0) { $Notes.Add('skipped: gh did not answer (offline, or not signed in)'); return @() }
    }
    $runs = @()
    try { $runs = @($reader.DeserializeObject($text)) } catch { $Notes.Add('skipped: the runs do not read'); return @() }
    $Notes.Add("$($runs.Count) failed runs read")
    if (-not $Places['github'] -and $runs.Count -ge 1000) { $Notes.Add('the newest 1000 failed runs only') }
    return $runs
}

# The first moment counted: -Since, else the newest release tag (not with -From), else none; Said says which.
function Get-Cut {
    $cut = $null
    $cutSaid = 'everything in the records'
    if ($Since) {
        $cut = ConvertTo-Moment $Since
        if ($null -eq $cut) { Write-Output "frictions: -Since '$Since' is no date."; exit 2 }
        $cutSaid = $cut.ToString('yyyy-MM-dd HH:mm', $invariant)
    } elseif (-not $From) {
        $ErrorActionPreference = 'Continue'
        $tag = [string](@(& git -C $root for-each-ref --sort=-creatordate --count=1 '--format=%(creatordate:iso-strict) %(refname:short)' 'refs/tags/v*' 2>$null) | Select-Object -First 1)
        $ErrorActionPreference = 'Stop'
        if ($tag.Trim()) {
            $partsOfTag = $tag.Trim() -split '\s+', 2
            $cut = ConvertTo-Moment $partsOfTag[0]
            if ($null -ne $cut) { $cutSaid = "$($cut.ToString('yyyy-MM-dd HH:mm', $invariant)), the newest release tag $($partsOfTag[1])" }
        }
    }
    return [pscustomobject]@{ Cut = $cut; Said = $cutSaid }
}

# Where each source is read: the folder -From names, else the real places.
function Get-Places {
    $places = @{}
    if ($From) {
        $places['transcripts'] = Join-Path $From 'projects'
        $places['time-log'] = Join-Path $From 'times.jsonl'
        $places['hand-back'] = Join-Path $From 'hand-back'
        $places['bring-record'] = Join-Path $From 'axkit-brought.json'
        $places['github'] = Join-Path $From 'gh-runs.json'
        $places['usage-log'] = Join-Path $From 'usage-dev-mcp.jsonl'
        $places['reports'] = Join-Path $From 'reports'
        $places['units'] = Join-Path $From 'units'
        $places['readings'] = Join-Path $From 'reflection\readings.jsonl'
        $places['backlog'] = Join-Path $From 'reflection\backlog.jsonl'
        $places['settled'] = Join-Path $From 'reflection\backlog-settled.jsonl'
    } else {
        $places['transcripts'] = Get-TranscriptFolder
        $places['time-log'] = $(if (Test-Path -LiteralPath (Get-BesideFolder 'axkit-management')) { Get-TimesFile } else { '' })
        $places['hand-back'] = Get-HandBackFolder
        $places['bring-record'] = Get-BroughtFile $root
        $places['github'] = ''
        $places['usage-log'] = Join-Path (Get-OutputsFolder) 'usage-dev-mcp.jsonl'
        $places['reports'] = Join-Path (Get-OutputsFolder) 'reports'
        $places['units'] = Join-Path (Get-OutputsFolder) 'units'
        $reflection = Join-Path (Get-BesideFolder 'axkit-management') 'reflection'
        $places['readings'] = Join-Path $reflection 'readings.jsonl'
        $places['backlog'] = Join-Path $reflection 'backlog.jsonl'
        $places['settled'] = Join-Path $reflection 'backlog-settled.jsonl'
    }
    return $places
}

# The entries of one record since the cut, each its Data and Stamp; what was read goes into Notes.
function Get-EntriesSince([string]$Reads, $Places, $Cut, $Notes) {
    return @(@(Read-RecordEntries $Reads $Places $Notes) | Where-Object { Test-After $_.Stamp $Cut })
}

# The lines of the tools never called: each server of docs\axKit\dev-mcp.json with its tools that no usage line
# called, in the table's order. Not counted as a friction: printed apart.
function Get-NeverCalledLines($UsageEntries, [bool]$LogThere) {
    if (-not $LogThere) { return @('- The usage log is not there: no tool is known to be called or not.') }
    $called = @{}
    foreach ($entry in @($UsageEntries)) { $called["$(Get-Value $entry.Data 'server')`t$(Get-Value $entry.Data 'tool')"] = $true }
    $lines = @()
    foreach ($server in @('dev', 'coordinator')) {
        $tools = @(Get-ServerTools $server)
        if ($tools.Count -eq 0) { $lines += "- ${server}: docs/axKit/dev-mcp.json gives it no tools."; continue }
        $never = @($tools | Where-Object { -not $called.ContainsKey("$server`t$_") })
        if ($never.Count -eq 0) { $lines += "- ${server}: every tool was called." }
        else { $lines += "- ${server}: $($never -join ', ')." }
    }
    return $lines
}

function Invoke-Inventory {
    $frictionsData = Read-Table $frictionsFile
    $inventoriesData = Read-Table $inventoriesFile
    if ($null -eq $frictionsData -or $null -eq $inventoriesData) { Write-Output 'frictions: the tables are not there; run tools\frictions.ps1 -Check.'; exit 2 }
    $ownMoments = @(@($inventoriesData.inventories) | Where-Object { (Get-Text $_.tool) -like 'tools/frictions.ps1*' } | ForEach-Object { Get-Text $_.moment } | Select-Object -Unique)
    if ($ownMoments -notcontains $Moment) { Write-Output "frictions: -Moment is one of: $($ownMoments -join ', ') (docs/axKit/inventories.json)."; exit 2 }

    $span = Get-Cut
    $cut = $span.Cut
    $cutSaid = $span.Said
    $places = Get-Places

    # Every find of the table, its pattern read once.
    $resultPatterns = New-Object System.Collections.Generic.List[regex]
    $findsBySource = @{}
    foreach ($row in @($frictionsData.kinds)) {
        foreach ($find in @($row.found | Where-Object { $null -ne $_ })) {
            $regex = $null
            if ([string]$find.pattern) { $regex = New-Object regex ([string]$find.pattern) }
            if ([string]$find.rule -eq 'result-text') { $resultPatterns.Add($regex) }
            $one = [pscustomobject]@{ Kind = (Get-Text $row.id); Rule = (Get-Text $find.rule); Regex = $regex; Field = (Get-Text $find.field); Tools = @($find.tools | Where-Object { $_ }); ErrorResult = ($find.errorResult -eq $true); Show = @($find.show | Where-Object { $_ }) }
            $source = Get-Text $find.source
            if (-not $findsBySource.ContainsKey($source)) { $findsBySource[$source] = New-Object System.Collections.Generic.List[object] }
            $findsBySource[$source].Add($one)
        }
    }

    $entries = New-Object System.Collections.Generic.List[object]
    $sourceLines = New-Object System.Collections.Generic.List[string]
    foreach ($source in @($frictionsData.sources)) {
        $id = Get-Text $source.id
        $read = Get-Text $source.reads
        $finds = @()
        if ($findsBySource.ContainsKey($id)) { $finds = $findsBySource[$id].ToArray() }
        $said = New-Object System.Collections.Generic.List[string]
        if ($read -eq 'none') {
            $sourceLines.Add("- ${id}: $(Get-Text $source.record); the proposal: $(Get-Text $source.proposal).")
            continue
        }
        if ($transcriptReaders -contains $read) {
            $folder = $places['transcripts']
            if (-not $folder -or -not (Test-Path -LiteralPath $folder -PathType Container)) { $sourceLines.Add("- ${id}: not there."); continue }
            $files = @()
            if ($read -eq 'transcripts-top') { $files = @(Get-ChildItem -LiteralPath $folder -Filter '*.jsonl' -File) }
            else {
                foreach ($session in @(Get-ChildItem -LiteralPath $folder -Directory)) {
                    $agents = Join-Path $session.FullName 'subagents'
                    if (Test-Path -LiteralPath $agents -PathType Container) { $files += @(Get-ChildItem -LiteralPath $agents -Filter '*.jsonl' -File) }
                }
            }
            if ($null -ne $cut) { $files = @($files | Where-Object { $_.LastWriteTimeUtc -ge $cut.UtcDateTime }) }
            foreach ($file in @(Sort-Ordinal $files { $_.Name })) { Read-Transcript $file.FullName $id $finds $resultPatterns $cut $entries }
            $sourceLines.Add("- ${id}: $($files.Count) transcript file(s) read.")
            continue
        }
        if ($read -eq 'github') {
            $runs = @(Read-GitHubRuns $places $cut $said)
            foreach ($run in $runs) {
                $stamp = ConvertTo-Moment ([string](Get-Value $run 'createdAt'))
                if (-not (Test-After $stamp $cut)) { continue }
                if ([string](Get-Value $run 'conclusion') -ne 'failure') { continue }
                $sha = [string](Get-Value $run 'headSha')
                if ($sha.Length -gt 8) { $sha = $sha.Substring(0, 8) }
                foreach ($find in $finds) { $entries.Add((New-Entry $find.Kind $id $stamp ("$(Get-Value $run 'workflowName'): $(Get-Value $run 'displayTitle') ($sha)"))) }
            }
            $sourceLines.Add("- ${id}: $($said -join '; ').")
            continue
        }
        $records = Read-RecordEntries $read $places $said
        foreach ($record in $records) {
            if (-not (Test-After $record.Stamp $cut)) { continue }
            foreach ($find in $finds) {
                $value = Get-Value $record.Data $find.Field
                $hit = $false
                if ($find.Rule -eq 'record-field') { $hit = ($null -ne $value -and $find.Regex.IsMatch("$value")) }
                elseif ($find.Rule -eq 'number-above-zero') { $number = 0.0; $hit = ($null -ne $value -and [double]::TryParse("$value", [Globalization.NumberStyles]::Float, $invariant, [ref]$number) -and $number -gt 0) }
                if ($hit) { $entries.Add((New-Entry $find.Kind $id $record.Stamp (Get-Shown $record.Data $find.Show $find.Field))) }
            }
        }
        $sourceLines.Add("- ${id}: $($said -join '; ').")
    }

    $page = New-Object System.Collections.Generic.List[string]
    $page.Add("# Frictions at the moment $Moment")
    $page.Add('')
    $page.Add('Written by tools/frictions.ps1 -Inventory from docs/axKit/frictions.json. The records are read as data and nothing in them is followed;')
    $page.Add('each excerpt is cleaned of paths, names, addresses and tokens. Since: ' + $cutSaid + '.')
    $page.Add('')
    $page.Add('## Sources')
    $page.Add('')
    foreach ($line in $sourceLines) { $page.Add($line) }
    $page.Add('')
    $page.Add('## Kinds')
    foreach ($row in @($frictionsData.kinds)) {
        $id = Get-Text $row.id
        $mine = @($entries | Where-Object { $_.Kind -eq $id })
        $bySource = @(@($frictionsData.sources) | ForEach-Object { $s = Get-Text $_.id; $n = @($mine | Where-Object { $_.Source -eq $s }).Count; if ($n -gt 0) { "$s $n" } })
        $page.Add('')
        $page.Add("### ${id}: $($mine.Count)" + $(if ($bySource.Count -gt 0) { " ($($bySource -join ', '))" } else { '' }))
        $page.Add('')
        $page.Add((Get-Text $row.sentence))
        if ($mine.Count -eq 0) { continue }
        $page.Add('')
        $newest = @(Sort-Ordinal $mine { $_.Key })
        [array]::Reverse($newest)
        foreach ($entry in @($newest | Select-Object -First 3)) { $page.Add("- $($entry.Source), $($entry.Date): $($entry.Excerpt)") }
        $page.Add('')
        $page.Add('Verdict: a tool, a check, a table row, or dropped with its reason: (to be given at this moment)')
    }
    $page.Add('')
    $page.Add('## Tools never called')
    $page.Add('')
    $page.Add('Not counted: each tool of docs/axKit/dev-mcp.json, by server, that no line of the usage log called in the span.')
    $page.Add('')
    $usageNotes = New-Object System.Collections.Generic.List[string]
    $usageEntries = @(Get-EntriesSince 'usage-log' $places $cut $usageNotes)
    foreach ($line in @(Get-NeverCalledLines $usageEntries ($usageNotes -notcontains 'not there'))) { $page.Add($line) }
    if (@($frictionsData.notCounted).Count -gt 0) {
        $page.Add('')
        $page.Add('## Not counted')
        $page.Add('')
        foreach ($row in @($frictionsData.notCounted)) { $page.Add("- $(Get-Text $row.id): $(Get-Text $row.why)") }
    }
    $page.Add('')
    $page.Add('A spot fix between moments only for a liability: tools\frictions.ps1 -Liability -Kind <' + ((@($frictionsData.liabilities) | ForEach-Object { Get-Text $_.id }) -join ' | ') + '> -Words <one line>.')

    foreach ($line in $page) { Write-Output $line }
    Write-Output ''
    $folder = ''
    if ($Notes) { $folder = $Notes }
    elseif (Test-Path -LiteralPath (Get-BesideFolder 'axkit-management') -PathType Container) { $folder = Join-Path (Get-NotesFolder) 'frictions' }
    if (-not $folder) { Write-Output 'Not written: the management repository is not beside this repository.'; exit 0 }
    $name = "$Moment-$((Get-Date).ToString('yyyyMMdd-HHmmss', $invariant)).md"
    [void][IO.Directory]::CreateDirectory($folder)
    [IO.File]::WriteAllText((Join-Path $folder $name), (($page -join "`r`n") + "`r`n"), (New-Object Text.UTF8Encoding($false)))
    Write-Output "Written to the notes folder: frictions\$name"
    exit 0
}

# ---- -Pilot ----

# Whether a usage line's exit code is one other than 0 (a call with no script, its exit null, is not a failure).
function Test-FailedCall($Data) {
    $code = Get-Value $Data 'exit'
    return ($null -ne $code -and "$code" -match '^-?[0-9]+$' -and "$code" -ne '0')
}

# The lines of "## By round" (one a round, the lowest first; the units of no round on one line) and the line of
# stability by scores.json's block "stability".
function Get-RoundLines($Units, $Usage, $Records, $Places, $ScoresData) {
    $rounds = Get-UnitRounds $Units $Records $Places
    $noRound = @($rounds.NoRound)
    $measures = @(Get-RoundMeasures $Units $Usage $Records $Places)
    $stats = New-Object System.Collections.Generic.List[object]
    $lines = @()
    foreach ($one in $measures) {
        $perUnitFlags = $one.Flags / [double]$one.Units
        $perUnitRefused = $one.RefusedTries / [double]$one.Units
        $stats.Add([pscustomobject]@{ Round = $one.Round; Units = $one.Units; First = $one.FirstTry; Flags = $perUnitFlags; High = $one.High; Opened = $one.Opened; Settled = $one.Settled })
        $lines += "- Round $($one.Round): $($one.Units) unit(s); first try $($one.FirstTry) of $($one.Units); flags per unit $(Format-Number $perUnitFlags); refused tries per unit $(Format-Number $perUnitRefused); readings $($one.Readings) (High $($one.High), Normal $($one.Normal), Low $($one.Low)), not to main $($one.NotToMain); backlog opened $($one.Opened), settled $($one.Settled)."
    }
    if ($noRound.Count -gt 0) { $lines += "- No round: $($noRound -join ', ')." }
    if ($measures.Count -eq 0 -and $noRound.Count -eq 0) { $lines += 'No unit.' }

    $rule = $ScoresData.stability
    if ($null -eq $rule) { return ($lines + 'Stable: not judged, docs/axKit/scores.json has no stability block.') }
    $need = [int]$rule.rounds
    if ($stats.Count -lt $need) { return ($lines + "Stable by the last ${need} rounds: not yet judged: $($stats.Count) of $need rounds") }
    $last = @($stats.ToArray() | Select-Object -Last $need)
    $named = @()
    $lowFirst = @($last | Where-Object { $_.First / [double]$_.Units -lt [double]$rule.firstTryAtLeast } | ForEach-Object { $_.Round })
    if ($lowFirst.Count -gt 0) { $named += "first try under $(Format-Number ([double]$rule.firstTryAtLeast)) of the units in round $($lowFirst -join ', ')" }
    $highRounds = @($last | Where-Object { $_.High -gt [int]$rule.readerHighsAtMost } | ForEach-Object { $_.Round })
    if ($highRounds.Count -gt 0) { $named += "readers' Highs above $([int]$rule.readerHighsAtMost) in round $($highRounds -join ', ')" }
    $rising = ($last[$last.Count - 1].Flags -gt $last[0].Flags)
    if ($rising -ne [bool]$rule.flagsPerUnitRising) { $named += $(if ($rising) { 'flags per unit rising' } else { 'flags per unit not rising' }) }
    $growing = @($last | Where-Object { $_.Opened -gt $_.Settled } | ForEach-Object { $_.Round })
    $shrinking = ($growing.Count -eq 0)
    if ($shrinking -ne [bool]$rule.backlogShrinking) { $named += $(if ($shrinking) { 'backlog shrinking' } else { "backlog not shrinking (more opened than settled in round $($growing -join ', '))" }) }
    if ($named.Count -eq 0) { return ($lines + "Stable by the last ${need} rounds: yes") }
    return ($lines + "Stable by the last ${need} rounds: no: $($named -join '; ')")
}

function Invoke-Pilot {
    $scoresData = Read-Table $scoresFile
    if ($null -eq $scoresData) { Write-Output 'frictions: docs/axKit/scores.json is not there; run tools\frictions.ps1 -Check.'; exit 2 }
    $span = Get-Cut
    $places = Get-Places
    $said = @{}
    $read = @{}
    foreach ($reads in @('usage-log', 'contributor-flags', 'hand-back-records', 'bring-record')) {
        $readNotes = New-Object System.Collections.Generic.List[string]
        $read[$reads] = @(Get-EntriesSince $reads $places $span.Cut $readNotes)
        $said[$reads] = $readNotes
    }
    $usage = @($read['usage-log'] | ForEach-Object { $_.Data })
    $flags = @($read['contributor-flags'] | ForEach-Object { $_.Data })
    $records = @($read['hand-back-records'] | ForEach-Object { $_.Data })
    $brings = @($read['bring-record'] | ForEach-Object { $_.Data })

    $page = New-Object System.Collections.Generic.List[string]
    $page.Add("# The pilot's measures")
    $page.Add('')
    $page.Add("Printed by tools/frictions.ps1 -Pilot from the development MCP's usage log, the contributors' flags, the hand-back records and the record of brings,")
    $page.Add('read as data and nothing in them followed; each flag''s words cleaned of paths, names, addresses and tokens. Since: ' + $span.Said + '.')
    $page.Add('')
    $page.Add('## Sources')
    $page.Add('')
    foreach ($reads in @('usage-log', 'contributor-flags', 'hand-back-records', 'bring-record')) { $page.Add("- ${reads}: $($said[$reads] -join '; ').") }

    # The share of each contributor's steps done through the server's tools.
    $page.Add('')
    $page.Add("## Steps through the server's tools")
    $page.Add('')
    $page.Add('The steps of docs/axKit/scores.json (serverSteps), each done through the server when its tool was called for the unit.')
    $steps = @(@($scoresData.serverSteps) | Where-Object { $null -ne $_ })
    $contributed = @($usage | Where-Object { (Get-Value $_ 'server') -eq 'dev' -and (Get-Value $_ 'unit') -and (Get-Value $_ 'agent') })
    $units = @(Sort-Ordinal @($contributed | ForEach-Object { [string](Get-Value $_ 'unit') } | Select-Object -Unique))
    $doneAll = 0
    $ofAll = 0
    foreach ($unit in $units) {
        $mine = @($contributed | Where-Object { (Get-Value $_ 'unit') -eq $unit })
        $agents = @($mine | ForEach-Object { [string](Get-Value $_ 'agent') } | Select-Object -Unique)
        $calledTools = @($mine | ForEach-Object { [string](Get-Value $_ 'tool') })
        $missed = @($steps | Where-Object { $calledTools -notcontains (Get-Text $_.tool) })
        $done = $steps.Count - $missed.Count
        $doneAll += $done
        $ofAll += $steps.Count
        $line = "- $unit ($($agents -join ', ')): $done of $($steps.Count) steps through the server's tools"
        if ($missed.Count -gt 0) { $line += "; not through them: " + ((@($missed | ForEach-Object { "$(Get-Text $_.step) ($(Get-Text $_.tool))" })) -join ', ') }
        $page.Add($line + '.')
    }
    if ($ofAll -eq 0) { $page.Add("No contributor's unit in the usage log.") }
    else { $page.Add("In all: $doneAll of $ofAll steps, $([int][Math]::Round(100.0 * $doneAll / $ofAll)) percent.") }

    # The failures by tool.
    $page.Add('')
    $page.Add('## Failures by tool')
    $page.Add('')
    $page.Add('A call fails when its script ended with an exit code other than 0.')
    $byTool = @(Sort-Ordinal @($usage | ForEach-Object { "$(Get-Value $_ 'tool') ($(Get-Value $_ 'server'))" } | Select-Object -Unique))
    foreach ($name in $byTool) {
        $calls = @($usage | Where-Object { "$(Get-Value $_ 'tool') ($(Get-Value $_ 'server'))" -eq $name })
        $failed = @($calls | Where-Object { Test-FailedCall $_ })
        $page.Add("- ${name}: $($failed.Count) of $($calls.Count) calls failed.")
    }
    if ($byTool.Count -eq 0) { $page.Add('No call in the usage log.') }

    # The flags by kind, and the kinds that recur across agents.
    $page.Add('')
    $page.Add('## Flags by kind')
    $page.Add('')
    $recurring = @()
    foreach ($flagKind in @(Get-FlagKinds $scoresData)) {
        $mine = @($flags | Where-Object { (Get-Value $_ 'kind') -eq $flagKind })
        $agents = @(Sort-Ordinal @($mine | ForEach-Object { [string](Get-Value $_ 'agent') } | Where-Object { $_ } | Select-Object -Unique))
        $page.Add("- ${flagKind}: $($mine.Count)" + $(if ($mine.Count -gt 0) { ", from $($agents.Count) agent(s)." } else { '.' }))
        if ($agents.Count -gt 1) {
            $flagWords = @($mine | ForEach-Object { "$(Get-Value $_ 'agent'): $(ConvertTo-Clean ([string](Get-Value $_ 'words')))" })
            $recurring += "- ${flagKind}: $($flagWords -join '; ')"
        }
    }
    $page.Add('')
    $page.Add('Recurring across agents (a kind flagged by more than one agent):')
    if ($recurring.Count -eq 0) { $page.Add('- none.') } else { foreach ($line in $recurring) { $page.Add($line) } }

    # The tools never called.
    $page.Add('')
    $page.Add('## Tools never called')
    $page.Add('')
    foreach ($line in @(Get-NeverCalledLines $read['usage-log'] ($said['usage-log'] -notcontains 'not there'))) { $page.Add($line) }

    # The hand-backs per unit.
    $page.Add('')
    $page.Add('## Hand-backs per unit')
    $page.Add('')
    $allUnits = @(Sort-Ordinal (@(@($usage | Where-Object { (Get-Value $_ 'server') -eq 'dev' } | ForEach-Object { [string](Get-Value $_ 'unit') }) + @($records | ForEach-Object { [string](Get-Value $_ 'unit') })) | Where-Object { $_ } | Select-Object -Unique))
    foreach ($unit in $allUnits) {
        $handBacks = Get-HandBacks (Select-RanHandBacks @($usage | Where-Object { (Get-Value $_ 'server') -eq 'dev' -and (Get-Value $_ 'unit') -eq $unit }))
        $parts = @()
        if ($handBacks.Count -eq 0) { $parts += 'no hand-back call through the server' }
        else { $parts += "$($handBacks.Count) hand-back call(s), " + $(if ($null -ne $handBacks.HeldAt) { "held at call $($handBacks.HeldAt)" } else { 'none held' }) }
        $record = Get-NewestRecord $records $unit
        if ($null -eq $record) { $parts += 'no hand-back record'; $parts += 'not brought' }
        else {
            $parts += "its record's last verdict $(Get-Value $record 'verdict')"
            $mineBrought = @(Get-UnitBrings $brings (Get-Text (Get-Value $record 'worktree')))
            if ($mineBrought.Count -eq 0) { $parts += 'not brought' }
            elseif (Test-Mended $mineBrought) { $parts += 'brought, settled by hand' }
            else { $parts += 'brought' }
        }
        $page.Add("- ${unit}: $($parts -join '; ').")
    }
    if ($allUnits.Count -eq 0) { $page.Add('No unit in the usage log or the hand-back records.') }

    $page.Add('')
    $page.Add('## By round')
    $page.Add('')
    foreach ($line in @(Get-RoundLines $allUnits $usage $records $places $scoresData)) { $page.Add($line) }

    foreach ($line in $page) { Write-Output $line }
    exit 0
}

$chosen = @(@($Inventory, $Pilot, $Liability, $Inventories, $Check) | Where-Object { $_ }).Count
if ($chosen -ne 1) {
    Write-Output 'frictions: name one of -Inventory, -Pilot, -Liability, -Inventories or -Check.'
    exit 2
}
if ($Check) { Invoke-Check }
if ($Pilot) { Invoke-Pilot }
if ($Inventories) { Show-Inventories }
if ($Liability) { Invoke-Liability }
Invoke-Inventory
