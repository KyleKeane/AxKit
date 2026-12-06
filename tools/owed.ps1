<#
.SYNOPSIS
Writes docs\axKit\owed.md, the one list of everything that is tested in code and not yet heard or tried for real; or
checks that the page is current (-Check).

.DESCRIPTION
Work that is built and tested is often still owed a check no test makes: a sentence heard with NVDA, a real outside
program, a situation no script reaches. Each such thing is written where it belongs, and this script gathers them
into one page, so that what is owed never rests on anyone's memory. The three sources:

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
the thing was heard or tried, the record's section becomes a dated pass. Then this script writes the page again.
The page is never edited by hand. test.ps1 and build.yml run -Check.
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
$documentPath = Join-Path $root 'docs\axKit\owed.md'
$cases = [IO.File]::ReadAllText((Join-Path $root 'docs\axKit\cases.json')) | ConvertFrom-Json
$owedFile = [IO.File]::ReadAllText((Join-Path $root 'docs\axKit\owed.json')) | ConvertFrom-Json
$recordLines = [IO.File]::ReadAllLines((Join-Path $root 'docs\axKit\nvda-test-record.md'))

# What is owed ends with a full stop. Its first letter stays as written: an app's name starts with a small a.
function Sentence([string]$text) {
    $trimmed = $text.Trim()
    if ($trimmed -match '[.?!]$') { return $trimmed }
    return $trimmed + '.'
}

# "axFile, axGIT and axTask", for the ear.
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
foreach ($line in $recordLines) {
    if ($line -match '^##+ Owed: (.+?)\s*$') {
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
    # for it (done by hand after the pass of 2026-11-16). The script is written with the entry, so any pass of it
    # with NVDA is one after the entry.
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
        # the entry has no pass with NVDA yet, though the script's other goals have one (found 2026-11-16, when
        # axGIT's and axMCP's refusals were taken off as heard by a pass made before their checks were written).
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

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# Owed')
$lines.Add('')
$lines.Add('Written by `tools/owed.ps1` from `docs/axKit/cases.json`, `docs/axKit/owed.json` and the Owed sections of')
$lines.Add('`docs/axKit/nvda-test-record.md`; never edit it by hand. Everything that is tested in code and not yet heard or')
$lines.Add('tried for real, by the kind of check it waits for. An entry leaves when its source changes: a case gets its proof,')
$lines.Add('an entry of `owed.json` is taken out once the thing was heard or tried, a section of the record becomes a dated')
$lines.Add('pass; then the script writes this page again.')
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

$text = ($lines -join "`r`n") + "`r`n"
if ($Check) {
    $current = if (Test-Path $documentPath) { [IO.File]::ReadAllText($documentPath) } else { '' }
    # Line endings aside: the checkout's are native, LF on CI.
    if (($current -replace "`r`n", "`n") -cne ($text -replace "`r`n", "`n")) {
        Write-Host 'docs/axKit/owed.md is not what its sources give: run tools\owed.ps1 and commit the page.'
        exit 1
    }

    Write-Host "docs/axKit/owed.md is current: $total owed."
    exit 0
}

[IO.File]::WriteAllText($documentPath, $text, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Wrote docs/axKit/owed.md: $total owed."
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0
