<#
.SYNOPSIS
Prints the owed page, the one list of everything that is tested in code and not yet heard or tried for real; or
checks its sources (-Check).

.DESCRIPTION
Work that is built and tested is often still owed a check no test makes: a sentence heard with NVDA, a real outside
program, a situation no script reaches. Each such thing is written where it belongs, and this script gathers them
into one page, printed to the output stream, so that what is owed never rests on anyone's memory. The three sources:

  docs\axKit\cases.json      a row with "owed" (a case without a proof; tools\cases.ps1 describes the fields). Its
                             kind is read off the first words of what is owed: "a window script ..." is a window
                             check, "a run of a real ..." a live check, "a test ..." a test in code. A row that
                             starts otherwise is refused, with these words.
  docs\axKit\owed.json       what is owed that no case and no section of the record holds: "about", a sentence on
                             the file, and "owed", a list of short sentences, each starting with its kind and a
                             colon, "hearing: " (to be heard with NVDA), "live: " (a real outside program or
                             situation) or "window: " (a window check on the hidden desktop). A hearing that a
                             script reaches ends with "(heard by tests/scripts/<app>/<name>.txt)": it leaves the
                             page by itself when docs\axKit\workflow-record.json holds a pass of that script with
                             NVDA listening.
  docs\axKit\nvda-test-record.md   every section whose heading starts with "Owed:". The page names the heading and
                             points there; the steps stay in the record.

The page groups them by kind: owed a hearing with NVDA; owed a live check with a real outside program or situation;
owed a window check on the hidden desktop; owed a test in code. Each entry is one sentence: a case's with its id, an
entry of owed.json as written, a section of the record named by its heading.

An entry leaves the page when its source changes: the case gets its proof, the entry of owed.json is taken out once
the thing was heard or tried, the record's section becomes a dated pass.

The entries of owed.json are written by this script, one call each, as text (every byte outside the entry stays as it
was), refusing what the check above refuses:

  add -Type <hearing|live|window> -Words <the sentence owed>
  change -Find <words of the entry> -Words <the new sentence> [-Type <kind>]   (the kind stays when -Type is left out)
  done -Find <words of the entry>                                              (the entry is taken out)

-Find must hold in exactly one entry (without regard to case), or the several are listed, each with its line number and
its first 100 characters, and nothing is written. -Line <n> names an entry by its line in owed.json, alone or with
-Find (change and done), for an entry too long to name by words. An
entry that ends "(heard by tests/<app>/<name>.txt)" must name a script that is there. -Repository is the repository's
folder, in place of this one (the tests, on copies). One line is printed for what was written.

Printing and -Check write nothing to disk. -Check reads the sources, refuses an entry whose kind cannot be told, with a line for
each, and says the count in one line; exit code 1 on a refusal, 0 otherwise. tools\pages.ps1 runs -Check, and so
test.ps1 and build.yml. The script stays ASCII.

.ROLE
  Group: write
  For: builder, coordinator
  Example: .\tools\owed.ps1 add -Type window -Words 'axCalc: the history says its length.'
#>
[CmdletBinding()]
param(
    [ValidateSet('', 'add', 'change', 'done')][string]$Command = '',
    [string]$Type = '',
    [string]$Words = '',
    [string]$Find = '',
    [int]$Line = 0,
    [switch]$Check,
    [string]$Repository = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
if ($Repository) { $root = $Repository }

if ($Command) {
    . (Join-Path $PSScriptRoot 'tracking-lines.ps1')
    $writeKinds = @('hearing', 'live', 'window')
    $file = Read-TrackingFile (Join-Path $root 'docs\axKit\owed.json') '^\s*"owed":\s*\[\s*$'
    if ($null -eq $file) { Write-Host 'owed: docs/axKit/owed.json has no "owed" list.'; exit 1 }
    $lines = @(Get-TrackingEntries $file)
    # Each line is one JSON string; the sentence of it as the page reads it.
    $sentences = @()
    foreach ($text in $lines) { $sentences += "$(@(ConvertFrom-Json ('[' + $text.Trim() + ']'))[0])" }
    # The entry the words name: one, or a refusal that lists the several.
    $at = -1
    if ($Command -ne 'add') {
        if (-not $Find -and $Line -lt 1) { Write-Host "owed: $Command needs -Find <words of the entry> or -Line <its line in owed.json>."; exit 1 }
        $first = $file.Open + 2
        $hits = @()
        for ($n = 0; $n -lt $sentences.Count; $n++) {
            if ($Find -and $sentences[$n].IndexOf($Find, [StringComparison]::OrdinalIgnoreCase) -lt 0) { continue }
            if ($Line -ge 1 -and $first + $n -ne $Line) { continue }
            $hits += $n
        }
        $named = "'$Find'"
        if ($Line -ge 1 -and $Find) { $named = "$named at line $Line" } elseif ($Line -ge 1) { $named = "line $Line" }
        if ($hits.Count -eq 0) { Write-Host "owed: no entry holds $named."; exit 1 }
        if ($hits.Count -gt 1) {
            Write-Host "owed: $($hits.Count) entries hold $named, say more of its words or give -Line:"
            foreach ($hit in $hits) { Write-Host "  line $($first + $hit): $($sentences[$hit].Substring(0, [Math]::Min(100, $sentences[$hit].Length)))" }
            exit 1
        }
        $at = $hits[0]
    }
    $entryText = ''
    if ($Command -ne 'done') {
        $entryKind = $Type
        if (-not $entryKind -and $at -ge 0) { $entryKind = ($sentences[$at] -split ':')[0] }
        if ($writeKinds -cnotcontains $entryKind) { Write-Host "owed: -Type must be hearing, live or window, the kinds owed.json starts an entry with."; exit 1 }
        if (-not $Words.Trim()) { Write-Host "owed: $Command needs -Words, the sentence owed."; exit 1 }
        # Words that already start with the entry's kind are not given it a second time.
        $sentenceWords = $Words.Trim()
        if ($sentenceWords.StartsWith("${entryKind}: ", [StringComparison]::Ordinal)) { $sentenceWords = $sentenceWords.Substring($entryKind.Length + 2).Trim() }
        if (-not $sentenceWords) { Write-Host "owed: $Command needs -Words, the sentence owed."; exit 1 }
        $entryText = "${entryKind}: $sentenceWords"
        if ($entryText -notmatch '^(hearing|live|window): (\S.*)$') { Write-Host 'owed: the entry does not start with hearing: , live: or window: '; exit 1 }
        if ($entryText -match '\(heard by (tests/[^)\s]+)\)$' -and -not (Test-Path (Join-Path $root $Matches[1]))) {
            Write-Host "owed: the entry names the script $($Matches[1]), which is not there"
            exit 1
        }
        try { $json = ConvertTo-JsonText $entryText } catch { Write-Host "owed: $($_.Exception.Message)."; exit 1 }
        if ($sentences -ccontains $entryText -and ($at -lt 0 -or $sentences[$at] -cne $entryText)) { Write-Host 'owed: an entry of these words is already there.'; exit 1 }
    }
    $short = ''
    if ($Command -eq 'add') {
        $lines += ('    ' + $json)
        $short = $entryText
    } elseif ($Command -eq 'change') {
        $lines[$at] = '    ' + $json
        $short = $entryText
    } else {
        $short = $sentences[$at]
        $rest = @()
        for ($n = 0; $n -lt $lines.Count; $n++) { if ($n -ne $at) { $rest += $lines[$n] } }
        $lines = $rest
    }
    Save-TrackingFile $file $lines
    $verb = @{ add = 'added'; change = 'changed'; done = 'taken out, done' }[$Command]
    Write-Host "owed: $verb $($short.Substring(0, [Math]::Min(90, $short.Length))) ($($lines.Count) entries)."
    exit 0
}
$cases = [IO.File]::ReadAllText((Join-Path $root 'docs\axKit\cases.json')) | ConvertFrom-Json
$owedFile = [IO.File]::ReadAllText((Join-Path $root 'docs\axKit\owed.json')) | ConvertFrom-Json
$recordLines = [IO.File]::ReadAllLines((Join-Path $root 'docs\axKit\nvda-test-record.md'))

# What is owed ends with a full stop. Its first letter stays as written: an app's name starts with a small a.
function Sentence([string]$text) {
    $trimmed = $text.Trim()
    if ($trimmed -match '[.?!]$') { return $trimmed }
    return $trimmed + '.'
}

# "axFile, axPass and axTask", for the ear.
function Join-Names($names) {
    $list = @($names)
    if ($list.Count -le 1) { return "$list" }
    return (($list[0..($list.Count - 2)] -join ', ') + ' and ' + $list[-1])
}

$kinds = [ordered]@{
    hearing = 'Owed a hearing with NVDA'
    live    = 'Owed a live check with a real outside program or situation'
    window  = 'Owed a window check on the hidden desktop'
    test    = 'Owed a test in code'
}
$entries = @{}
foreach ($kind in $kinds.Keys) { $entries[$kind] = New-Object System.Collections.Generic.List[string] }
$problems = @()
# The hearings the workflow record itself proves (below), listed at the page's end and not counted as owed.
$heard = New-Object System.Collections.Generic.List[string]
$record = [IO.File]::ReadAllText((Join-Path $root 'docs\axKit\workflow-record.json')) | ConvertFrom-Json

# The NVDA test record's own Owed sections: named, with the place, never copied.
foreach ($recordLine in $recordLines) {
    if ($recordLine -match '^##+ Owed: (.+?)\s*$') {
        $entries['hearing'].Add("- The NVDA test record: $(Sentence $Matches[1]) The steps are in ``docs/axKit/nvda-test-record.md``, under the heading ""Owed:"" with these words.")
    }
}

foreach ($entry in @($owedFile.owed)) {
    if (-not $entry) { continue }
    if ($entry -notmatch '^(hearing|live|window): (\S.*)$') {
        $firstWords = (@($entry.Trim() -split '\s+') | Select-Object -First 5) -join ' '
        $problems += "docs/axKit/owed.json: the owed entry that starts '$firstWords' does not start with hearing: , live: or window: "
        continue
    }
    $kind = $Matches[1]
    $what = $Matches[2]
    # A hearing that names the script which says the sentence, "... (heard by tests/scripts/<app>/<name>.txt)",
    # leaves the page by itself once the workflow record holds a pass of every goal of that script with NVDA
    # listening: in such a pass every expected sentence must also be spoken by NVDA. Nobody reads a pass's report
    # for it. The script is written with the entry, so any pass of it with NVDA is one after the entry.
    if ($kind -eq 'hearing' -and $what -match '^(.*\S)\s*\(heard by (tests/[^)\s]+)\)$') {
        $what = $Matches[1]
        $script = $Matches[2]
        if (-not (Test-Path (Join-Path $root $script))) {
            $problems += "docs/axKit/owed.json: the owed entry '$what' names the script $script, which is not there"
            continue
        }
        $goals = @($record.goals | Where-Object { $_.script -eq $script })
        $unheard = @($goals | Where-Object { -not $_.tiers.nvda -or $_.tiers.nvda.last.result -ne 'passed' })
        # Every goal and check the script holds now must be in the record: a check added to an older script for
        # the entry has no pass with NVDA yet, though the script's other goals have one (otherwise the entry would be
        # taken off as heard by a pass made before its check was written).
        $titles = @(Get-Content -LiteralPath (Join-Path $root $script) -Encoding UTF8 | Where-Object { $_ -match '^# (Goal|Check): (.+?)\s*$' } | ForEach-Object { ($_ -replace '^# (Goal|Check): ', '').Trim() })
        $missing = @($titles | Where-Object { $title = $_; -not ($goals | Where-Object { $_.goal -eq $title }) })
        if ($goals.Count -gt 0 -and $unheard.Count -eq 0 -and $missing.Count -eq 0) {
            $heard.Add("- $(Sentence $what) Heard: ``$script`` passed with NVDA at $($goals[0].tiers.nvda.last.commit).")
            continue
        }
        $what = "$what (leaves when ``$script`` has passed with NVDA)"
    }
    $entries[$kind].Add("- $(Sentence $what)")
}

foreach ($row in $cases.rows) {
    if (-not $row.owed) { continue }
    $kind = if ($row.owed -match '^a window script\b') { 'window' } elseif ($row.owed -match '^a run of a real\b') { 'live' } elseif ($row.owed -match '^a test\b') { 'test' } else { '' }
    if (-not $kind) {
        $problems += "docs/axKit/cases.json: $($row.id): what is owed starts with none of 'a window script', 'a run of a real', 'a test', so its kind cannot be told"
        continue
    }
    $where = if (@($row.apps).Count -eq 1 -and @($row.apps)[0] -ceq 'all') { 'every app' } else { Join-Names $row.apps }
    $entries[$kind].Add("- $($row.id), $where, $($row.thing) $($row.situation): $(Sentence $row.owed)")
}

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host $_ }
    Write-Host 'The sources are described at the top of tools/owed.ps1.'
    exit 1
}

$total = 0
foreach ($kind in $kinds.Keys) { $total += $entries[$kind].Count }
if ($Check) {
    Write-Host "The sources of what is owed hold: $total owed."
    exit 0
}

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# Owed')
$lines.Add('')
$lines.Add('Printed by `tools/owed.ps1` from `docs/axKit/cases.json`, `docs/axKit/owed.json` and the Owed sections of')
$lines.Add('`docs/axKit/nvda-test-record.md`. Everything that is tested in code and not yet heard or')
$lines.Add('tried for real, by the kind of check it waits for. An entry leaves when its source changes: a case gets its proof,')
$lines.Add('an entry of `owed.json` is taken out once the thing was heard or tried, a section of the record becomes a dated')
$lines.Add('pass.')
$lines.Add('')
$lines.Add('## Where it stands')
$lines.Add('')
$lines.Add("- $total owed in all.")
foreach ($kind in $kinds.Keys) {
    $lines.Add("- $($kinds[$kind]): $($entries[$kind].Count).")
}

foreach ($kind in $kinds.Keys) {
    if ($entries[$kind].Count -eq 0) { continue }
    $lines.Add('')
    $lines.Add('## ' + $kinds[$kind])
    $lines.Add('')
    foreach ($entry in $entries[$kind]) { $lines.Add($entry) }
}

if ($heard.Count -gt 0) {
    $lines.Add('')
    $lines.Add('## Heard since, by the workflow record')
    $lines.Add('')
    $lines.Add('No longer owed: the script each names passed with NVDA listening (`docs/axKit/workflow-record.json`).')
    $lines.Add('')
    foreach ($entry in $heard) { $lines.Add($entry) }
}

Write-Output $lines
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0
