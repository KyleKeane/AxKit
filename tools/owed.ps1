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
                             NVDA listening, of each of its goals and checks, and git says the script has not
                             changed since (a commit after the pass, or a change not committed, keeps it on the page
                             until a pass at or after the change; so does a pass at a commit git does not know).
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
  change -Find <words of the entry> -Append <words>                            (the words added to the entry's end,
                                                                               before its "(heard by ...)" if it has one)
  done -Find <words of the entry>                                              (the entry is taken out)

-Find must hold in exactly one entry (without regard to case), or the several are listed, each with its line number and
its first 100 characters, and nothing is written. -Line <n> names an entry by its line in owed.json, alone or with
-Find (change and done), for an entry too long to name by words. An
entry that ends "(heard by tests/<app>/<name>.txt)" must name a script that is there. -Repository is the repository's
folder, in place of this one (the tests, on copies). One line is printed for what was written.

An entry leaves owed.json only once it is done or changed, and says so: done and change write it into the file's second
list, "left", as "<day>, done: <the entry>" or "<day>, changed: <the entry>", and take out of that list what the commits
below no longer have. -Check compares the file with HEAD and with the commit HEAD shares with origin/main, and refuses an
entry that is gone and not in "left". Where there is no earlier commit to compare with, as on GitHub, it says so.

Printing and -Check write nothing to disk. -Check reads the sources, refuses an entry whose kind cannot be told, with a line for
each, and says the count in one line; exit code 1 on a refusal, 0 otherwise. tools\pages.ps1 runs -Check, and so
test.ps1 and build.yml. The script stays ASCII.

.ROLE
  Group: write
  For: builder, coordinator, writer
  Example: .\tools\owed.ps1 add -Type window -Words 'axCalc: the history says its length.'
#>
[CmdletBinding()]
param(
    [ValidateSet('', 'add', 'change', 'done')][string]$Command = '',
    [string]$Type = '',
    [string]$Words = '',
    [string]$Append = '',
    [string]$Find = '',
    [int]$Line = 0,
    [switch]$Check,
    [string]$Repository = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
if ($Repository) { $root = $Repository }

# The commits owed.json is compared with, each once, and the entries it had at each.
$shared = $false
function Get-ComparedCommits {
    return @(@(foreach ($asked in @(, @('rev-parse', '--verify', '--quiet', 'HEAD')) + @(, @('merge-base', 'HEAD', 'origin/main'))) {
        $said = Get-GitOutputBytes $root $asked
        if ($null -ne $said) { [Text.Encoding]::ASCII.GetString($said).Trim(); if ($asked[0] -ceq 'merge-base') { $script:shared = $true } }
    }) | Select-Object -Unique)
}
function Read-CommittedEntries([string]$Commit) {
    $said = Get-GitOutputBytes $root @('show', "${Commit}:docs/axKit/owed.json")
    if ($null -eq $said) { return @() }
    return @(([Text.Encoding]::UTF8.GetString($said).TrimStart([char]0xFEFF) | ConvertFrom-Json).owed | Where-Object { $_ })
}
# An entry of "left" as the entry it was, without its day and its word.
function Get-EntryLeft([string]$Said) { return $Said -replace '^\d{4}-\d{2}-\d{2}, (done|changed): ', '' }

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
        $given = $Words
        if ($Append.Trim()) {
            # -Append: the entry's own words with the words added at their end, before a "(heard by ...)" that ends them.
            if ($Command -ne 'change' -or $Words.Trim()) { Write-Host 'owed: -Append goes with change alone, in place of -Words.'; exit 1 }
            $own = $sentences[$at].Substring($sentences[$at].IndexOf(':') + 1).Trim()
            $tail = ''
            if ($own -match '^(.*\S)(\s*\(heard by tests/[^)\s]+\))$') { $own = $Matches[1]; $tail = $Matches[2] }
            # A space between, but before a comma, a semicolon or a full stop.
            $joint = if ($Append.Trim() -match '^[,;.]') { '' } else { ' ' }
            $given = $own + $joint + $Append.Trim() + $tail
        }
        if (-not $given.Trim()) { Write-Host "owed: $Command needs -Words, the sentence owed."; exit 1 }
        # Words that already start with the entry's kind are not given it a second time.
        $sentenceWords = $given.Trim()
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
    # What left says so, in the file's second list. A file without that list, as the small ones of the tests, gets none;
    # -Check compares it with the commits all the same.
    $leftFile = if ($Command -ne 'add') { Read-TrackingFile $file.Path '^\s*"left":\s*\[\s*$' } else { $null }
    if ($null -ne $leftFile) {
        . (Join-Path $PSScriptRoot 'hand-back-record.ps1')
        $committed = @(foreach ($commit in @(Get-ComparedCommits)) { Read-CommittedEntries $commit })
        $leftLines = @(foreach ($one in @(Get-TrackingEntries $leftFile)) { if ($committed -ccontains (Get-EntryLeft "$(@(ConvertFrom-Json ('[' + $one.Trim() + ']'))[0])")) { $one } })
        $leftLines += '    ' + (ConvertTo-JsonText "$([DateTime]::Now.ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture)), $(if ($Command -eq 'done') { 'done' } else { 'changed' }): $($sentences[$at])")
        Save-TrackingFile $leftFile $leftLines
    }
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

# "axFile, axPass and axList", for the ear.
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

# The scripts changed after a commit, asked of git once for each commit: for each file of tests the newest commit
# after it that changed the file. $null for a commit git does not know (a shallow clone, a commit of another history).
$changedAfter = @{}
# The scripts changed in the working tree and not committed, asked of git once; empty where the folder is no
# repository of git.
$uncommitted = $null
$isRepository = Test-Path -LiteralPath (Join-Path $root '.git')

# Why a script's pass with NVDA no longer counts, or '' when it does: the script changed in a commit after one of its
# goals' last passes, or changed and is not committed, or a pass names a commit git does not know (no change can be
# ruled out then, so the entry stays). A commit recorded over work not yet committed ("<sha>+") counts as that commit,
# as tools\window-passes.ps1 reads it: a change committed after it is after the pass.
function Get-ChangeAfterPass([string]$scriptPath, [string[]]$commits) {
    if (-not $isRepository) { return '' }
    foreach ($commit in @($commits | Select-Object -Unique)) {
        $sha = $commit.TrimEnd('+')
        if (-not $changedAfter.ContainsKey($sha)) {
            $known = $null
            if ($sha -match '^[0-9a-fA-F]{4,40}$') {
                # --quiet: nothing on the error stream, which Windows PowerShell would turn into an error under Stop.
                git -C $root rev-parse --verify --quiet "$sha^{commit}" | Out-Null
                if ($LASTEXITCODE -eq 0) {
                    $known = @{}
                    $newest = ''
                    foreach ($text in @(git -C $root log --format=commit:%h --name-only "$sha..HEAD" -- tests/scripts tests/nvda-scripts)) {
                        if ($text -match '^commit:(\S+)$') { $newest = $Matches[1]; continue }
                        if ($text -and -not $known.ContainsKey($text)) { $known[$text] = $newest }
                    }
                }
            }
            $changedAfter[$sha] = $known
        }
        $after = $changedAfter[$sha]
        if ($null -eq $after) { return "its pass at $commit is a commit git does not know here" }
        if ($after.ContainsKey($scriptPath)) { return "it changed at $($after[$scriptPath]), after its pass at $commit" }
    }
    if ($null -eq $script:uncommitted) {
        $script:uncommitted = @{}
        foreach ($text in @(git -C $root status --porcelain -- tests/scripts tests/nvda-scripts)) {
            if ($text.Length -gt 3) { $script:uncommitted[$text.Substring(3).Trim('"')] = $true }
        }
    }
    if ($script:uncommitted.ContainsKey($scriptPath)) { return 'it changed after its pass and is not committed' }
    return ''
}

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
    # for it. A pass counts only when the script has not changed since it (Get-ChangeAfterPass): a script mended
    # after its pass, a sentence or a step of it, was not heard as it is now.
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
            $change = Get-ChangeAfterPass $script @($goals | ForEach-Object { "$($_.tiers.nvda.last.commit)" })
            if (-not $change) {
                $heard.Add("- $(Sentence $what) Heard: ``$script`` passed with NVDA at $($goals[0].tiers.nvda.last.commit).")
                continue
            }
            $what = "$what (leaves when ``$script`` has passed with NVDA again: $change)"
        } else {
            $what = "$what (leaves when ``$script`` has passed with NVDA)"
        }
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

if ($Check) {
    . (Join-Path $PSScriptRoot 'hand-back-record.ps1')
    $commits = @(Get-ComparedCommits)
    $leftEntries = @($owedFile.left | Where-Object { $_ } | ForEach-Object { if ($_ -match '^\d{4}-\d{2}-\d{2}, (done|changed): \S') { Get-EntryLeft $_ } else { $problems += "docs/axKit/owed.json: an entry of ""left"" does not start with its day and done: or changed: ($($_.Substring(0, [Math]::Min(60, $_.Length))))" } })
    $gone = @(foreach ($commit in $commits) { Read-CommittedEntries $commit }) | Where-Object { @($owedFile.owed) -cnotcontains $_ -and $leftEntries -cnotcontains $_ } | Select-Object -Unique
    foreach ($entry in $gone) { $problems += "docs/axKit/owed.json: an entry is gone and nothing says that it was done: put it back, and take it out with tools\owed.ps1 done once it was heard or tried: $($entry.Substring(0, [Math]::Min(120, $entry.Length)))" }
    if ($commits.Count -eq 0) { Write-Host 'Not compared: git gives no commit here, so an entry that left owed.json is not seen.' }
    elseif (-not $shared) { Write-Host 'Compared with HEAD alone: there is no commit here that it shares with origin/main, so an entry that HEAD itself took out is not seen.' }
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
