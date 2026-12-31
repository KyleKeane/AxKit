<#
.SYNOPSIS
Prints the checklist of a release, each step of process.json's moment "release" with its state; records a step done
by hand (-Done), fails while a step owed before release.ps1 goes on is not recorded or src changed after its record
(-Check), or says in one line what is still owed after the newest release's tag (-Summary).

.DESCRIPTION
The maintainer, 2026-12-19: "ensure whatever release work you do becomes documented and enforced with a checklist so
that we are being systematic and will continue to respect whatever practices that are working". The checklist is
docs\axKit\process.json, the moment "release", and stays its one statement: this script reads the steps from there.
Each step says in its field "record" whether it is recorded here: "before" (done by hand before release.ps1 goes on:
the audit, the sweep of open work, the reflection, the check of the new-app script, tools\check-new-app.ps1,
run by hand and recorded once it ended in ok), "after" (done by hand after the tag: the Store) or empty (a
script's own step, or one release.ps1 holds itself). tools\process.ps1 -Check refuses a step of the moment that is
done by hand and has no "record", so a new step done by hand joins the checklist or the quick checks fail.

The record is docs\axKit\release-record.json, committed and kept for good: for each release (its version and its
name) one line per step done, with the day, the full commit of HEAD when it was recorded and "how", one or two
sentences of what was seen or decided. It is a public file: no personal data, no report text, no secret.

The forms:

  (no switch) [-Version <v>]   the checklist of the release as a short page, each step in order with its state:
                               "done <day>: <how>", "owed", "owed again: src changed after it was recorded (<n>
                               commits)", "owed, after the tag", or "held by release.ps1" / "held by <script>" for a
                               step without a record. Without -Version it is the version release.ps1 would take next:
                               the newest numbered section of CHANGELOG.md when its tag is not made yet, else the
                               newest release of the record whose tag is not made; else it says to name one.
  -Version <v> [-Name <word>] -Done <step> -How <words>
                               writes the step's line (the day from the clock, the commit from HEAD), in place of an
                               older line of the same step. The name is -Name, else the word after the version in its
                               CHANGELOG.md heading ("## 6.0.0 Ash"), else the one the record has. Refused, exit 2: a
                               step the moment does not have, a step whose "record" is empty, an empty -How, and a
                               tree with a change not committed under src (the commit written would not be what was
                               looked at). The record file it changes is left in the working tree, to be committed.
  -Version <v> -Check          exit 1, naming each step and the line to run, while a "before" step of the release is
                               not recorded, or is owed again: a file under src changed in a commit after the
                               record's commit. The rule is tools\window-passes.ps1's: a notes file under src (a .md)
                               counts as no change, and documents and tools alone do not undo a record. No count, no
                               time limit, no threshold. Once the release's tag v<v> is made, its steps are read as
                               they were recorded: what came after the tag (its own commit among it) does not undo
                               them. release.ps1 runs it and refuses, and its rehearsal shows it when given a version.
  -Summary                     one line for tools\session-start.ps1, starting "release steps: ": for the newest
                               release of the record, once its tag is made, the "after" steps not recorded; it ends in
                               "ok" when none is owed, and exits with 1 when one is.

Without -Done nothing is written. Exit code 0, 1 when something is owed (-Check, -Summary), 2 when a form was
refused or not given what it needs. The script stays ASCII.

.EXAMPLE
  .\tools\release-steps.ps1                    the checklist of the release in hand, when it can be told
  .\tools\release-steps.ps1 -Version 6.1.0     the checklist of 6.1.0
  .\tools\release-steps.ps1 -Version 6.1.0 -Name Ember -Done audit -How "Read every change since 6.0.0; two repairs, both committed."
  .\tools\release-steps.ps1 -Version 6.1.0 -Check
  .\tools\release-steps.ps1 -Summary

.ROLE
  Group: release
  For: coordinator, scripts
  Example: .\tools\release-steps.ps1
#>
[CmdletBinding()]
param([string]$Version = '', [string]$Name = '', [string]$Done = '', [string]$How = '', [switch]$Check, [switch]$Summary)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$processPath = Join-Path $root 'docs\axKit\process.json'
$recordPath = Join-Path $root 'docs\axKit\release-record.json'
$changelogPath = Join-Path $root 'CHANGELOG.md'
. (Join-Path $root 'tools\ordinal.ps1')
$defaultAbout = 'The record of each release''s checklist (docs/axKit/process.json, the moment "release"): for every step done by hand, the day it was done, the commit it was done at and what was seen or decided. Written by tools/release-steps.ps1 -Done, never by hand; release.ps1 refuses while a step owed before it is not recorded, or a file under src changed after its record. Kept for good. A public file: no personal data, no report text, no secret.'

# git's lines on the error stream must not end the script under Stop (Windows PowerShell 5.1); the exit code is read.
# The setting is this function's own.
function Invoke-Git([string[]]$words) {
    $ErrorActionPreference = 'Continue'
    $lines = @(& git -C $root @words 2>$null)
    $script:gitExit = $LASTEXITCODE
    return $lines
}

function Test-Tag([string]$ofVersion) {
    return (@(Invoke-Git @('tag', '--list', "v$ofVersion")) | Where-Object { "$_".Trim() }).Count -gt 0
}

# The steps of the moment "release", in their order.
function Get-Steps {
    $data = [IO.File]::ReadAllText($processPath, [Text.Encoding]::UTF8) | ConvertFrom-Json
    $moment = @(@($data.moments) | Where-Object { $_.id -eq 'release' })
    if ($moment.Count -ne 1) { return @() }
    return @($moment[0].steps)
}

# The record: its about text and its releases, each with Version, Name and Steps (Step, Date, Commit, How).
function Read-Record {
    $about = $defaultAbout
    $releases = New-Object System.Collections.Generic.List[object]
    if (Test-Path -LiteralPath $recordPath) {
        $data = [IO.File]::ReadAllText($recordPath, [Text.Encoding]::UTF8) | ConvertFrom-Json
        if ("$($data.about)".Trim()) { $about = "$($data.about)" }
        foreach ($entry in @($data.releases)) {
            if ($null -eq $entry) { continue }
            $lines = New-Object System.Collections.Generic.List[object]
            foreach ($line in @($entry.steps)) {
                if ($null -eq $line) { continue }
                $lines.Add([pscustomobject]@{ Step = "$($line.step)"; Date = "$($line.date)"; Commit = "$($line.commit)"; How = "$($line.how)" })
            }
            $releases.Add([pscustomobject]@{ Version = "$($entry.version)"; Name = "$($entry.name)"; Steps = $lines })
        }
    }
    return [pscustomobject]@{ About = $about; Releases = $releases }
}

# A string as JSON writes it, ASCII alone: what is not printable ASCII is written as \uXXXX.
function ConvertTo-JsonText([string]$text) {
    $built = New-Object System.Text.StringBuilder
    [void]$built.Append('"')
    foreach ($c in $text.ToCharArray()) {
        $code = [int]$c
        if ($code -eq 34) { [void]$built.Append('\"') }
        elseif ($code -eq 92) { [void]$built.Append('\\') }
        elseif ($code -lt 32 -or $code -gt 126) { [void]$built.Append(('\u{0:x4}' -f $code)) }
        else { [void]$built.Append($c) }
    }
    [void]$built.Append('"')
    return $built.ToString()
}

# The record written whole, the releases by version and each release's steps in the moment's order.
function Write-Record($record, $order) {
    $sorted = @(Sort-Ordinal @($record.Releases | ForEach-Object { $_ }) { Get-VersionKey $_.Version })
    $out = New-Object System.Collections.Generic.List[string]
    $out.Add('{')
    $out.Add('  "about": ' + (ConvertTo-JsonText $record.About) + ',')
    if ($sorted.Count -eq 0) {
        $out.Add('  "releases": []')
    } else {
        $out.Add('  "releases": [')
        for ($i = 0; $i -lt $sorted.Count; $i++) {
            $entry = $sorted[$i]
            $out.Add('    {')
            $out.Add('      "version": ' + (ConvertTo-JsonText $entry.Version) + ', "name": ' + (ConvertTo-JsonText $entry.Name) + ',')
            $out.Add('      "steps": [')
            $lines = @(Sort-Ordinal @($entry.Steps | ForEach-Object { $_ }) { '{0:D3}' -f [array]::IndexOf($order, $_.Step) })
            for ($j = 0; $j -lt $lines.Count; $j++) {
                $line = $lines[$j]
                $comma = if ($j -lt $lines.Count - 1) { ',' } else { '' }
                $out.Add('        { "step": ' + (ConvertTo-JsonText $line.Step) + ', "date": ' + (ConvertTo-JsonText $line.Date) + ', "commit": ' + (ConvertTo-JsonText $line.Commit) + ', "how": ' + (ConvertTo-JsonText $line.How) + ' }' + $comma)
            }
            $out.Add('      ]')
            $close = if ($i -lt $sorted.Count - 1) { '    },' } else { '    }' }
            $out.Add($close)
        }
        $out.Add('  ]')
    }
    $out.Add('}')
    [IO.File]::WriteAllText($recordPath, (($out -join "`r`n") + "`r`n"), (New-Object System.Text.UTF8Encoding($false)))
}

# A version as a key that sorts as the numbers do: each number at a fixed width.
function Get-VersionKey([string]$ofVersion) {
    return ((@($ofVersion -split '\.') | ForEach-Object { '{0:D6}' -f [int]$_ }) -join '.')
}

# The newest of the releases given, by their numbers; nothing when none is given.
function Get-Newest($releases) {
    $sorted = @(Sort-Ordinal @($releases | ForEach-Object { $_ }) { Get-VersionKey $_.Version })
    if ($sorted.Count -eq 0) { return $null }
    return $sorted[$sorted.Count - 1]
}

function Find-Release($record, [string]$ofVersion) {
    return @($record.Releases | Where-Object { $_.Version -eq $ofVersion }) | Select-Object -First 1
}

# The numbered sections of CHANGELOG.md, newest first: Version and Name (the word after the version, when it is one).
function Get-ChangelogSections {
    if (-not (Test-Path -LiteralPath $changelogPath)) { return @() }
    $found = @()
    foreach ($line in [IO.File]::ReadAllLines($changelogPath)) {
        if ($line -match '^## (\d+\.\d+\.\d+)(?:\s+(.*))?$') {
            # Both groups are read before the next match, which sets $Matches anew.
            $number = $Matches[1]
            $word = "$($Matches[2])".Trim()
            if ($word -notmatch '^[A-Za-z][A-Za-z -]*$') { $word = '' }
            $found += [pscustomobject]@{ Version = $number; Name = $word }
        }
    }
    return $found
}

# The version release.ps1 would take next: the newest numbered section of the changelog while its tag is not made,
# else the newest release of the record without its tag; nothing when neither says.
function Get-NextVersion($record) {
    $sections = @(Get-ChangelogSections)
    if ($sections.Count -gt 0 -and -not (Test-Tag $sections[0].Version)) { return $sections[0].Version }
    $open = Get-Newest @($record.Releases | Where-Object { -not (Test-Tag $_.Version) })
    if ($open) { return $open.Version }
    return ''
}

function Get-RunLine([string]$ofVersion, [string]$step) {
    return "tools\release-steps.ps1 -Version $ofVersion -Done $step -How ""<what was seen or decided>"""
}

# Each step of the moment with its state: Id, Kind (before, after, held), Owed (true or false) and Said (plain words).
function Get-States($steps, $entry, [string]$ofVersion) {
    $tagged = Test-Tag $ofVersion
    foreach ($step in $steps) {
        $kind = "$($step.record)".Trim()
        if ($kind -eq '') {
            $holder = if ("$($step.script)" -eq 'release.ps1' -or "$($step.enforced)" -match 'release\.ps1') { 'release.ps1' } elseif ("$($step.script)".Trim()) { "$($step.script)" } else { "$($step.enforced)" }
            [pscustomobject]@{ Id = "$($step.id)"; Kind = 'held'; Owed = $false; Said = "held by $holder" }
            continue
        }
        $line = $null
        if ($entry) { $line = @($entry.Steps | Where-Object { $_.Step -eq "$($step.id)" }) | Select-Object -First 1 }
        if (-not $line) {
            $said = if ($kind -eq 'after') { 'owed, after the tag' } else { 'owed' }
            [pscustomobject]@{ Id = "$($step.id)"; Kind = $kind; Owed = $true; Said = $said }
            continue
        }
        # The sentence's own full stop is left off: the page puts one after the state.
        $doneSaid = "done $($line.Date): $("$($line.How)".TrimEnd('.'))"
        if ($kind -eq 'before' -and -not $tagged) {
            Invoke-Git @('rev-parse', '--verify', '--quiet', "$($line.Commit)^{commit}") | Out-Null
            if ($script:gitExit -ne 0) {
                [pscustomobject]@{ Id = "$($step.id)"; Kind = $kind; Owed = $true; Said = "owed again: the commit it was recorded at ($($line.Commit)) is not in this repository" }
                continue
            }
            $changes = @(Invoke-Git @('log', '--format=%h', "$($line.Commit)..HEAD", '--', 'src', ':(exclude,glob)src/**/*.md') | Where-Object { "$_".Trim() })
            if ($changes.Count -gt 0) {
                $counted = if ($changes.Count -eq 1) { '1 commit' } else { "$($changes.Count) commits" }
                [pscustomobject]@{ Id = "$($step.id)"; Kind = $kind; Owed = $true; Said = "owed again: src changed after it was recorded ($counted, the newest $($changes[0])); it was $doneSaid" }
                continue
            }
        }
        [pscustomobject]@{ Id = "$($step.id)"; Kind = $kind; Owed = $false; Said = $doneSaid }
    }
}

# ---- the forms ----

$forms = [int]$Check.IsPresent + [int]$Summary.IsPresent + [int]($Done -ne '')
if ($forms -gt 1) {
    Write-Host 'Give one of -Done, -Check and -Summary, or none for the page.'
    exit 2
}
if ($Version -ne '' -and $Version -notmatch '^\d+\.\d+\.\d+$') {
    Write-Host "The version is three numbers, like 6.1.0 (got '$Version')."
    exit 2
}

$steps = @(Get-Steps)
if ($steps.Count -eq 0) {
    Write-Host 'docs\axKit\process.json has no moment "release" with steps: nothing to check against.'
    exit 2
}
$order = [string[]]@($steps | ForEach-Object { "$($_.id)" })
$record = Read-Record

if ($Summary) {
    $newest = Get-Newest $record.Releases
    if (-not $newest) {
        Write-Host 'release steps: the record holds no release yet: ok'
        exit 0
    }
    if (-not (Test-Tag $newest.Version)) {
        Write-Host "release steps: release $($newest.Version) is in hand, not tagged yet (its checklist: tools\release-steps.ps1 -Version $($newest.Version)): ok"
        exit 0
    }
    $owedAfter = @(Get-States $steps $newest $newest.Version | Where-Object { $_.Kind -eq 'after' -and $_.Owed })
    if ($owedAfter.Count -eq 0) {
        Write-Host "release steps: release $($newest.Version): every step after the tag is recorded: ok"
        exit 0
    }
    $named = @($owedAfter | ForEach-Object { "the step $($_.Id)" }) -join ' and '
    $verb = if ($owedAfter.Count -eq 1) { 'is' } else { 'are' }
    Write-Host "release steps: release $($newest.Version): $named $verb not recorded: do it, then $(Get-RunLine $newest.Version $owedAfter[0].Id)"
    exit 1
}

if ($Done -ne '') {
    if ($Version -eq '') {
        Write-Host 'Name the release: -Version <x.y.z> -Done <step> -How <words>.'
        exit 2
    }
    $step = @($steps | Where-Object { "$($_.id)" -eq $Done }) | Select-Object -First 1
    if (-not $step) {
        Write-Host "Not recorded: the moment ""release"" of docs\axKit\process.json has no step '$Done'. Its steps: $($order -join ', ')."
        exit 2
    }
    if (-not "$($step.record)".Trim()) {
        Write-Host "Not recorded: the step $Done is not recorded by hand (its ""record"" is empty in docs\axKit\process.json): it is held by its script or by release.ps1."
        exit 2
    }
    $said = (("$How" -split '\s+') | Where-Object { $_ }) -join ' '
    if ($said -eq '') {
        Write-Host "Not recorded: -How is empty. Say in one or two sentences what was seen or decided at the step $Done."
        exit 2
    }
    $uncommitted = @(Invoke-Git @('status', '--porcelain', '--', 'src') | Where-Object { "$_".Trim() })
    if ($uncommitted.Count -gt 0) {
        Write-Host "Not recorded: src holds $($uncommitted.Count) change(s) not committed, so the commit written would not be what was looked at. Commit them first, then record the step."
        exit 2
    }
    $head = "$(Invoke-Git @('rev-parse', 'HEAD'))".Trim()
    if ($script:gitExit -ne 0 -or $head -notmatch '^[0-9a-f]{40}$') {
        Write-Host 'Not recorded: git could not say the commit of HEAD.'
        exit 2
    }

    $entry = Find-Release $record $Version
    $fromChangelog = @(Get-ChangelogSections | Where-Object { $_.Version -eq $Version }) | Select-Object -First 1
    $named = if ($Name.Trim()) { $Name.Trim() } elseif ($fromChangelog -and $fromChangelog.Name) { $fromChangelog.Name } elseif ($entry) { $entry.Name } else { '' }
    if (-not $entry) {
        $entry = [pscustomobject]@{ Version = $Version; Name = $named; Steps = (New-Object System.Collections.Generic.List[object]) }
        $record.Releases.Add($entry)
    }
    $entry.Name = $named
    $kept = New-Object System.Collections.Generic.List[object]
    foreach ($line in $entry.Steps) { if ($line -and $line.Step -ne $Done) { $kept.Add($line) } }
    $kept.Add([pscustomobject]@{ Step = $Done; Date = (Get-Date -Format 'yyyy-MM-dd'); Commit = $head; How = $said })
    $entry.Steps = $kept
    Write-Record $record $order
    $title = if ($named) { "$Version $named" } else { $Version }
    Write-Host "Recorded: release $title, the step $Done, at $($head.Substring(0, 12)), in docs/axKit/release-record.json: commit it."
    exit 0
}

if ($Check) {
    if ($Version -eq '') {
        Write-Host 'Name the release: -Version <x.y.z> -Check.'
        exit 2
    }
    $entry = Find-Release $record $Version
    $owed = @(Get-States $steps $entry $Version | Where-Object { $_.Kind -eq 'before' -and $_.Owed })
    $before = @($steps | Where-Object { "$($_.record)" -eq 'before' } | ForEach-Object { "$($_.id)" })
    if ($owed.Count -eq 0) {
        Write-Host "Release ${Version}: every step owed before release.ps1 goes on is recorded and current ($($before -join ', '))."
        exit 0
    }
    foreach ($one in $owed) {
        Write-Host "$($one.Id): $($one.Said). When it is done: $(Get-RunLine $Version $one.Id)"
    }
    Write-Host "Release ${Version}: $($owed.Count) of $($before.Count) step(s) owed before release.ps1 goes on (docs/axKit/release-record.json); what each step is: tools\process.ps1 -Moment release."
    exit 1
}

# ---- the page ----
$shown = $Version
if ($shown -eq '') {
    $shown = "$(Get-NextVersion $record)"
    if (-not $shown) {
        $sections = @(Get-ChangelogSections)
        $newestSection = if ($sections.Count -gt 0) { " The newest section of CHANGELOG.md, $($sections[0].Version), is released (its tag v$($sections[0].Version) is made)." } else { '' }
        Write-Host "Which release is in hand cannot be told:$newestSection Name it: tools\release-steps.ps1 -Version <x.y.z>"
        exit 2
    }
}
$entry = Find-Release $record $shown
$fromChangelog = @(Get-ChangelogSections | Where-Object { $_.Version -eq $shown }) | Select-Object -First 1
$title = if ($entry -and $entry.Name) { "$shown $($entry.Name)" } elseif ($fromChangelog -and $fromChangelog.Name) { "$shown $($fromChangelog.Name)" } else { $shown }
$states = @(Get-States $steps $entry $shown)
"# The checklist of release $title"
''
'The steps of docs/axKit/process.json, the moment "release", in their order, against docs/axKit/release-record.json. What each step is: tools\process.ps1 -Moment release.'
if (Test-Tag $shown) { "The tag v$shown is made: the steps before it are read as they were recorded." }
''
$number = 0
foreach ($state in $states) {
    $number++
    $run = if ($state.Owed) { " When it is done: $(Get-RunLine $shown $state.Id)" } else { '' }
    "$number. $($state.Id): $($state.Said).$run"
}
$beforeStates = @($states | Where-Object { $_.Kind -eq 'before' })
$afterStates = @($states | Where-Object { $_.Kind -eq 'after' })
''
"Before release.ps1 goes on: $(@($beforeStates | Where-Object { -not $_.Owed }).Count) of $($beforeStates.Count) recorded and current. After the tag: $(@($afterStates | Where-Object { -not $_.Owed }).Count) of $($afterStates.Count) recorded."
exit 0
