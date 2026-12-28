<#
.SYNOPSIS
Mutation testing of a script that gates main: small deliberate faults, made by fixed operators and chosen by a seed,
each tried against the test classes that run the script; the share the tests catch is the score.

.DESCRIPTION
The maintainer, 2026-12-28: "make sure the tests are not over-fitted, by mutation testing among other ways: small
deliberate faults put into the code, the share the tests catch as a measured score". The planted proofs of
docs\axKit\test-proofs.json are hand-chosen faults; this script makes them from the code itself, by the operators of
docs\axKit\mutants.json and a seeded order, so that the score measures the tests and not the chooser.

  tools\mutants.ps1 <script> [-Count <n>] [-Seed <n>] [-Operators <ids>]

Each mutant is a find and a put on one line of the script (the operators: compare-flip, logic-swap, not-drop,
bool-flip, exit-change, skip-drop). A line whose text occurs twice in the script is passed over (its find would not be
one place); a comment line, the header and a here-string are never mutated, nor is a comment's, a string's text. The
mutants are chosen by a pseudo-random order seeded by -Seed (1 unless given: the same seed, the same mutants), -Count
of them (10 unless given). Each is tried as tools\test-proofs.ps1 -Against tries a planted fault: in a copy of the
repository, against the test classes that run the script (the "Runs it" line of tools\touches.ps1 for it), killed when
a test fails and survived when every test passes.

The page: a line for each mutant, its operator, its line and killed or survived; each survivor with its find and its
put, unless docs\axKit\mutants.json lists it under "equivalent" (script, find, put, why: a mutant that cannot change
behaviour) and it survived: then it is equivalent and left out of the score; the score, killed over tried, with its 95
percent Wilson interval; and the last line, "Mutation score of <script>: <k> of <n>, <p> (<lo> to <hi>)". Exit 0 when the
mutants were tried, a survivor being a finding and no failure; 1 when they could not be tried (the classes fail without
a fault, no class runs the script); 2 for a call that is not understood.

  -All               each script of "gate" in mutants.json (the scripts that gate main), -Count mutants each.
  -List              the mutants made, none tried (no copy, no test run).
  -Classes <list>    the classes to run, "<Project>.Tests/<Class>" with commas, in place of touches.ps1's line (for this
                     script's own tests).
  -Runner <script>   a script of the repository run in the copy in place of dotnet test, its exit code not 0 a test
                     failing (for this script's own tests, with a stand-in test).

It is run by the coordinator (-All) and is never run against the real gate scripts by a test. A run is slow: a copy of
the repository, the build of the tests once, and the classes once for each mutant. The script stays ASCII.

.EXAMPLE
  .\tools\mutants.ps1 tools\hand-back.ps1 -Count 5 -List          the five mutants of seed 1, none tried
  .\tools\mutants.ps1 tools\bring.ps1 -Seed 7 -Operators compare-flip,exit-change
  .\tools\mutants.ps1 -All -Count 10                              every gate script

.ROLE
  Group: check
  For: coordinator
  Example: .\tools\mutants.ps1 tools\hand-back.ps1 -Count 10
#>
[CmdletBinding()]
param([Parameter(Position = 0)][string]$Target = '', [int]$Count = 10, [int]$Seed = 1, [string]$Operators = '', [switch]$All, [switch]$List, [string]$Classes = '', [string]$Runner = '')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
$powershell = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
$tablePath = Join-Path $root 'docs\axKit\mutants.json'

if (-not $All -and $Target -eq '') { Write-Host 'Give a script, or -All: tools\mutants.ps1 <script> [-Count <n>] [-Seed <n>] [-Operators <ids>].'; exit 2 }
if ($All -and $Target -ne '') { Write-Host 'Give a script or -All, not both.'; exit 2 }
if ($Count -lt 1) { Write-Host 'Give -Count 1 or more.'; exit 2 }
if (-not (Test-Path -LiteralPath $tablePath -PathType Leaf)) { Write-Host "No docs\axKit\mutants.json: the operators are read from it."; exit 2 }
try { $table = [IO.File]::ReadAllText($tablePath, [Text.Encoding]::UTF8) | ConvertFrom-Json }
catch { Write-Host "mutants.json does not read as JSON: $($_.Exception.Message)"; exit 2 }

$known = @($table.operators | ForEach-Object { "$($_.id)" })
$wanted = @($Operators -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
foreach ($one in $wanted) { if ($known -notcontains $one) { Write-Host "No operator '$one' in mutants.json: $($known -join ', ')."; exit 2 } }
$chosenOperators = @($table.operators | Where-Object { $wanted.Count -eq 0 -or $wanted -contains "$($_.id)" })

# For each character of a line whether it is code: outside a string and before a comment.
function Get-CodeMask([string]$Line) {
    $mask = New-Object 'bool[]' $Line.Length
    $quote = [char]0
    $at = 0
    while ($at -lt $Line.Length) {
        $c = $Line[$at]
        if ($quote -ne [char]0) {
            if ($quote -eq '"' -and $c -eq '`') { $at += 2; continue }
            if ($c -eq $quote) { $quote = [char]0 }
        } elseif ($c -eq '"' -or $c -eq "'") { $quote = $c }
        elseif ($c -eq '#' -and ($at -eq 0 -or [char]::IsWhiteSpace($Line[$at - 1]))) { break }
        else { $mask[$at] = $true }
        $at++
    }
    return , $mask
}

# The mutants a script's text allows: Operator, Number (the line), Find (the line's text), Put; the line passed over
# when its text occurs twice, and the lines of comments, the header and here-strings never read.
function Get-Candidates([string]$Text) {
    $found = New-Object System.Collections.Generic.List[object]
    $lines = $Text.Split([char]10)
    $inBlock = $false
    $inHere = ''
    for ($at = 0; $at -lt $lines.Count; $at++) {
        $line = $lines[$at]
        $trimmed = $line.Trim()
        if ($inBlock) { if ($trimmed.Contains('#>')) { $inBlock = $false }; continue }
        if ($inHere -ne '') { if ($trimmed.StartsWith($inHere)) { $inHere = '' }; continue }
        if ($trimmed.StartsWith('<#')) { if (-not $trimmed.Contains('#>')) { $inBlock = $true }; continue }
        if ($trimmed.EndsWith("@'")) { $inHere = "'@"; continue }
        if ($trimmed.EndsWith('@"')) { $inHere = '"@'; continue }
        if ($trimmed -eq '' -or $trimmed.StartsWith('#')) { continue }
        $mask = $null
        foreach ($operator in $chosenOperators) {
            for ($pair = 0; $pair -lt @($operator.finds).Count; $pair++) {
                $pattern = New-Object regex ("$(@($operator.finds)[$pair])", [Text.RegularExpressions.RegexOptions]::IgnoreCase)
                if ($null -eq $mask) { $mask = Get-CodeMask $line }
                $hit = $null
                foreach ($match in $pattern.Matches($line)) {
                    if ($match.Index -lt $mask.Length -and $mask[$match.Index]) { $hit = $match; break }
                }
                if ($null -eq $hit) { continue }
                # The put as written in the table: <1> is the first group's text, every other character literal.
                $made = "$(@($operator.puts)[$pair])"
                for ($group = 1; $group -lt $hit.Groups.Count; $group++) { $made = $made.Replace("<$group>", $hit.Groups[$group].Value) }
                $put = $line.Substring(0, $hit.Index) + $made + $line.Substring($hit.Index + $hit.Length)
                if ($put -ceq $line) { continue }
                $found.Add([pscustomobject]@{ Operator = "$($operator.id)"; Number = $at + 1; Find = $line; Put = $put })
            }
        }
    }
    # A find held more than once is no one place: its mutants are passed over.
    $unique = New-Object System.Collections.Generic.List[object]
    foreach ($candidate in $found) {
        $times = 0
        $from = 0
        while (($from = $Text.IndexOf($candidate.Find, $from, [StringComparison]::Ordinal)) -ge 0) { $times++; $from += $candidate.Find.Length }
        if ($times -eq 1) { $unique.Add($candidate) }
    }
    return $unique.ToArray()
}

# The 95 percent Wilson interval of k in n, as fractions.
function Get-Wilson([int]$K, [int]$N) {
    $z = 1.96
    $p = $K / $N
    $denominator = 1 + $z * $z / $N
    $centre = ($p + $z * $z / (2 * $N)) / $denominator
    $half = $z * [Math]::Sqrt($p * (1 - $p) / $N + $z * $z / (4 * $N * $N)) / $denominator
    return [pscustomobject]@{ Low = [Math]::Max(0.0, [double]($centre - $half)); High = [Math]::Min(1.0, [double]($centre + $half)) }
}

function Format-Percent([double]$Fraction) { return ('{0}%' -f [int][Math]::Round($Fraction * 100, [MidpointRounding]::AwayFromZero)) }

# The classes that run a script: "<Project>.Tests/<Class>", from the "Runs it" line of tools\touches.ps1.
function Get-RunningClasses([string]$Relative) {
    if ($Classes.Trim() -ne '') { return @($Classes -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ }) }
    if ($Runner -ne '') { return @() }
    $ErrorActionPreference = 'Continue'
    $lines = @(& $powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'tools\touches.ps1') $Relative 2>&1 | ForEach-Object { "$_" })
    $ErrorActionPreference = 'Stop'
    $names = New-Object System.Collections.Generic.List[string]
    $inPart = $false
    foreach ($line in $lines) {
        if ($line -match '^Runs it:') { $inPart = $true; continue }
        if ($inPart -and $line -notmatch '^\s') { break }
        if (-not $inPart) { continue }
        $parts = [regex]::Match($line, 'test\.ps1\s+(\w+)\s+-Class\s+(.+)$')
        if (-not $parts.Success) { continue }
        foreach ($class in @($parts.Groups[2].Value -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })) { $names.Add("$($parts.Groups[1].Value).Tests/$class") }
    }
    return @($names | Select-Object -Unique)
}

function Invoke-Mutants([string]$Given) {
    $relative = $Given.Replace('\', '/').TrimStart('.', '/')
    $full = Join-Path $root ($relative -replace '/', '\')
    if (-not (Test-Path -LiteralPath $full -PathType Leaf)) { Write-Host "No script $Given in the repository."; return 2 }
    $text = [IO.File]::ReadAllText($full).Replace("`r`n", "`n")
    $candidates = @(Get-Candidates $text)
    if ($candidates.Count -eq 0) { Write-Host "$relative holds no line the operators can mutate."; return 1 }
    # A shuffle of the candidates (Fisher and Yates) by the seed: the same seed, the same mutants.
    $dice = New-Object System.Random($Seed)
    $order = [int[]](0..($candidates.Count - 1))
    for ($at = $order.Length - 1; $at -gt 0; $at--) {
        $other = $dice.Next($at + 1)
        $kept = $order[$at]; $order[$at] = $order[$other]; $order[$other] = $kept
    }
    $mutants = @()
    $number = 0
    foreach ($index in @($order | Select-Object -First $Count)) {
        $number++
        $candidate = $candidates[$index]
        $mutants += [pscustomobject]@{ Id = "m$number"; Operator = $candidate.Operator; Number = $candidate.Number; Find = $candidate.Find; Put = $candidate.Put }
    }
    Write-Host "mutants of ${relative} (seed $Seed): $($mutants.Count) of $($candidates.Count) possible."
    if ($List) {
        foreach ($mutant in $mutants) { Write-Host "$($mutant.Id): $($mutant.Operator), line $($mutant.Number): find '$($mutant.Find.Trim())' put '$($mutant.Put.Trim())'" }
        return 0
    }
    $running = @(Get-RunningClasses $relative)
    if ($running.Count -eq 0 -and $Runner -eq '') { Write-Host "No test class runs ${relative}: the Runs it line of tools\touches.ps1 names none."; return 1 }
    $folder = Join-Path ([IO.Path]::GetTempPath()) 'axkit-work'
    [void][IO.Directory]::CreateDirectory($folder)
    $faultsFile = Join-Path $folder ('mutants-' + [Guid]::NewGuid().ToString('N') + '.json')
    $document = [ordered]@{ classes = $running; faults = @($mutants | ForEach-Object { [ordered]@{ id = $_.Id; fault = @([ordered]@{ file = $relative; find = $_.Find; put = $_.Put }) } }) }
    if ($Runner -ne '') { $document['runner'] = $Runner.Replace('\', '/') }
    [IO.File]::WriteAllText($faultsFile, (ConvertTo-Json -InputObject $document -Depth 8), (New-Object Text.UTF8Encoding($false)))
    $verdicts = @{}
    $ErrorActionPreference = 'Continue'
    try {
        $output = @(& $powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'tools\test-proofs.ps1') -Against $faultsFile 2>&1 | ForEach-Object { "$_" })
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = 'Stop'
        Remove-Item -LiteralPath $faultsFile -Force -ErrorAction SilentlyContinue
    }
    foreach ($line in $output) {
        $one = [regex]::Match($line, '^(killed|survived|not tried): (m\d+): ?(.*)$')
        if ($one.Success) { $verdicts[$one.Groups[2].Value] = [pscustomobject]@{ Verdict = $one.Groups[1].Value; Words = $one.Groups[3].Value } }
    }
    if ($verdicts.Count -eq 0) {
        foreach ($line in @($output | Where-Object { $_.Trim() } | Select-Object -Last 6)) { Write-Host $line }
        Write-Host "The mutants of $relative could not be tried (exit $code)."
        return 1
    }
    $equivalents = @(@($table.equivalent) | Where-Object { $null -ne $_ -and "$($_.script)".Replace('\', '/') -eq $relative })
    $killedCount = 0
    $survivedCount = 0
    $equivalentCount = 0
    $notTriedCount = 0
    $survivors = New-Object System.Collections.Generic.List[string]
    foreach ($mutant in $mutants) {
        $verdict = $verdicts[$mutant.Id]
        $state = if ($null -eq $verdict) { 'not tried' } else { $verdict.Verdict }
        if ($state -eq 'survived') {
            $listed = @($equivalents | Where-Object { "$($_.find)" -ceq $mutant.Find -and "$($_.put)" -ceq $mutant.Put })
            if ($listed.Count -gt 0) { $state = 'equivalent'; $equivalentCount++; Write-Host "$($mutant.Id): $($mutant.Operator), line $($mutant.Number): equivalent, left out of the score: $($listed[0].why)"; continue }
            $survivedCount++
            $survivors.Add("survivor $($mutant.Id): $($mutant.Operator), line $($mutant.Number): find '$($mutant.Find.Trim())' put '$($mutant.Put.Trim())'")
        } elseif ($state -eq 'killed') { $killedCount++ }
        else { $notTriedCount++ }
        Write-Host "$($mutant.Id): $($mutant.Operator), line $($mutant.Number): $state"
    }
    foreach ($line in $survivors) { Write-Host $line }
    if ($notTriedCount -gt 0) { Write-Host "$notTriedCount mutant(s) could not be tried and are left out of the score." }
    $tried = $killedCount + $survivedCount
    if ($tried -eq 0) { Write-Host "Mutation score of ${relative}: 0 of 0, none tried (none to none)"; return 1 }
    $wilson = Get-Wilson $killedCount $tried
    Write-Host "Mutation score of ${relative}: $killedCount of $tried, $(Format-Percent ($killedCount / $tried)) ($(Format-Percent $wilson.Low) to $(Format-Percent $wilson.High))"
    return 0
}

if ($All) {
    $failed = 0
    foreach ($gated in @($table.gate)) {
        Write-Host ''
        if ((Invoke-Mutants "$gated") -ne 0) { $failed++ }
    }
    Write-Host ''
    Write-Host "mutants: $(@($table.gate).Count) gate script(s), $failed not tried."
    exit $(if ($failed -gt 0) { 1 } else { 0 })
}
exit (Invoke-Mutants $Target)
