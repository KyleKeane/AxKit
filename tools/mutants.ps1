<#
.SYNOPSIS
Mutation testing of a script that gates main: small deliberate faults, made by fixed operators and chosen by a seed,
each tried against the test classes that run the script; the share the tests catch is the score.

.DESCRIPTION
The maintainer, 2026-12-28: "make sure the tests are not over-fitted, by mutation testing among other ways: small
deliberate faults put into the code, the share the tests catch as a measured score"; and the same day, "mutation
testing at each round's end in place of the per-test proof at hand-back". This script is the one measure of the
tests' strength: it makes its faults from the code itself, by the operators of docs\axKit\mutants.json and a seeded
order, so that the score measures the tests and not the chooser. At a round's end the coordinator runs it over each
script the round changed, and each survivor becomes a test in the next round (docs/axKit/process.json, the moment
"round-end", the step "mutants"). A run that tried its mutants in the main checkout writes the empty file
axkit-round-mutants in its .git folder, by whose time tools\wave.ps1 says that a round ended without one.

  tools\mutants.ps1 <script> [-Count <n>] [-Seed <n>] [-Operators <ids>]

Each mutant is a find and a put on one line of the script (the operators: compare-flip, logic-swap, not-drop,
bool-flip, exit-change, skip-drop). A line whose text occurs twice in the script is passed over (its find would not be
one place); a comment line, the header and a here-string are never mutated, nor is a comment's, a string's text. The
mutants are chosen by a pseudo-random order seeded by -Seed (1 unless given: the same seed, the same mutants), -Count
of them (10 unless given). They are tried in one copy of the repository (git ls-files, tracked and new, under a run
folder of tools\run-folder.ps1), against the test classes that run the script (the "Runs it" line of
tools\touches.ps1 for it), in one of the computer's test-run slots (tools\test-slot.ps1): the classes are run once on
the copy as it is, and must pass; then each mutant is planted alone, the classes run, and the file put back. Killed
when a test fails, survived when every test passes, not tried when it could not be planted or the run failed another
way.

The page: a line for each mutant, its operator, its line and killed or survived; each survivor with its find and its
put, unless docs\axKit\mutants.json lists it under "equivalent" (script, find, put, why: a mutant that cannot change
behaviour) and it survived: then it is equivalent and left out of the score; the score, killed over tried, with its 95
percent Wilson interval; and the last line, "Mutation score of <script>: <k> of <n>, <p> (<lo> to <hi>)". Exit 0 when the
mutants were tried, a survivor being a finding and no failure; 1 when they could not be tried (the classes fail without
a fault, no class runs the script, the script lies under tests/); 2 for a call that is not understood.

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

# git in the copy, which must end with 0.
function Invoke-CopyGit([string]$CopyRoot, [string[]]$Words) {
    $ErrorActionPreference = 'Continue'
    & git -C $CopyRoot @Words 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "git $($Words -join ' ') in the copy failed" }
}

# A test project built in the copy, in the Test build (tools\build-kind.ps1): '' when it built, else why not.
function Build-CopyProject([string]$CopyRoot, [string]$Project) {
    $ErrorActionPreference = 'Continue'
    Push-Location -LiteralPath $CopyRoot
    try { $lines = @(& dotnet build "tests\$Project\$Project.csproj" --configuration (Get-BuildKind 'play') --nologo -v q 2>&1 | ForEach-Object { "$_" }); $code = $LASTEXITCODE }
    finally { Pop-Location }
    if ($code -ne 0) { return "the build of $Project in the copy failed: $((@($lines | Where-Object { $_ -match 'error' }) | Select-Object -First 3) -join ' | ')" }
    return ''
}

# The classes run on the copy as it stands, or the runner in their place (its exit code not 0 a test failing): Failed
# names what failed, Said is the reason when nothing could be run.
function Invoke-CopyClasses([string]$CopyRoot, [string]$ResultsFolder, [string[]]$Running, [string]$RunnerPath) {
    $failed = New-Object System.Collections.Generic.List[string]
    if ($RunnerPath -ne '') {
        $ErrorActionPreference = 'Continue'
        $lines = @(& $powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $CopyRoot ($RunnerPath -replace '/', '\')) 2>&1 | ForEach-Object { "$_" })
        $code = $LASTEXITCODE
        if ($code -ne 0) { $failed.Add("the runner ended with exit $code $(@($lines | Where-Object { $_.Trim() }) | Select-Object -First 1)") }
        return [pscustomobject]@{ Failed = $failed.ToArray(); Said = '' }
    }
    $byProject = [ordered]@{}
    foreach ($one in $Running) {
        $project = $one.Split('/')[0]
        if (-not $byProject.Contains($project)) { $byProject[$project] = @() }
        $byProject[$project] += $one.Split('/')[1]
    }
    $outerRun = $env:AXKIT_TEST_RUN
    foreach ($project in @($byProject.Keys)) {
        $name = 'r' + [Guid]::NewGuid().ToString('N').Substring(0, 12) + '.trx'
        $filter = (@($byProject[$project]) | ForEach-Object { "FullyQualifiedName~.$_." }) -join '|'
        Push-Location -LiteralPath $CopyRoot
        try {
            $env:AXKIT_TEST_RUN = if ($outerRun) { $outerRun } else { 'mu' + [Guid]::NewGuid().ToString('N').Substring(0, 8) }
            $lines = @(Invoke-OnOwnDesktop dotnet test "tests\$project\$project.csproj" --configuration (Get-BuildKind 'play') --no-build --nologo -v q --filter $filter --logger "trx;LogFileName=$name" --results-directory $ResultsFolder)
        } finally {
            if ($outerRun) { $env:AXKIT_TEST_RUN = $outerRun } else { Remove-Item Env:AXKIT_TEST_RUN -ErrorAction SilentlyContinue }
            Pop-Location
        }
        $trx = Join-Path $ResultsFolder $name
        if (-not (Test-Path -LiteralPath $trx)) { return [pscustomobject]@{ Failed = @(); Said = "no test of $project ran in the copy: $((@($lines | Where-Object { $_.Trim() }) | Select-Object -First 2) -join ' | ')" } }
        $xml = New-Object System.Xml.XmlDocument
        $xml.Load($trx)
        foreach ($result in @($xml.GetElementsByTagName('UnitTestResult'))) {
            if ($result.GetAttribute('outcome') -eq 'Failed') { $failed.Add($result.GetAttribute('testName')) }
        }
        Remove-Item -LiteralPath $trx -Force
    }
    return [pscustomobject]@{ Failed = $failed.ToArray(); Said = '' }
}

# The mutants of one script tried in one copy of the repository, in one of the computer's test-run slots (none within a
# test run, whose slot is held): the classes run on the copy as it is (they must pass), then each mutant planted alone,
# the classes run and the file put back. Gives Verdicts, by each mutant's id its Verdict (killed, survived or not
# tried), and Said, why nothing was tried when nothing was. The checkout itself is never written.
function Invoke-InCopy([string]$Relative, [string[]]$Running, $Mutants) {
    $verdicts = @{}
    $classPattern = New-Object regex '^([A-Za-z0-9_.]+)/(\w+)$'
    $bad = @($Running | Where-Object { -not $classPattern.IsMatch($_) })
    if ($bad.Count -gt 0) { return [pscustomobject]@{ Verdicts = $verdicts; Said = "$($bad -join ', ') is not <Project>.Tests/<Class>." } }
    $runnerPath = $Runner.Trim().Replace('\', '/')
    if ($runnerPath -ne '' -and ($runnerPath.Contains('..') -or [IO.Path]::IsPathRooted($runnerPath) -or -not (Test-Path -LiteralPath (Join-Path $root ($runnerPath -replace '/', '\')) -PathType Leaf))) {
        return [pscustomobject]@{ Verdicts = $verdicts; Said = "the runner '$runnerPath' is no script of the repository." }
    }
    $projects = @($Running | ForEach-Object { $_.Split('/')[0] } | Select-Object -Unique)
    $isCode = $Relative -match '\.(cs|csproj)$'
    . (Join-Path $root 'tools\run-folder.ps1')
    . (Join-Path $root 'tools\test-slot.ps1')
    if ($runnerPath -eq '') {
        . (Join-Path $root 'tools\own-desktop.ps1')
        . (Join-Path $root 'tools\build-kind.ps1')
    }
    $runFolder = Get-RunFolder $root 'axkit-mutants'
    $copyRoot = Join-Path $runFolder 'axkit'
    $resultsFolder = Join-Path $runFolder 'results'
    Write-Host "Copying the repository into $copyRoot ..."
    if (Test-Path -LiteralPath $runFolder) { Remove-Item -LiteralPath $runFolder -Recurse -Force }
    [void][IO.Directory]::CreateDirectory($copyRoot)
    [void][IO.Directory]::CreateDirectory($resultsFolder)
    $ErrorActionPreference = 'Continue'
    $listed = (& git -C $root ls-files -z --cached --others --exclude-standard 2>$null) -join ''
    $listedCode = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    if ($listedCode -ne 0) { return [pscustomobject]@{ Verdicts = $verdicts; Said = 'git ls-files failed in the checkout.' } }
    foreach ($file in @($listed.Split([char]0) | Where-Object { $_ })) {
        $from = Join-Path $root ($file -replace '/', '\')
        if (-not (Test-Path -LiteralPath $from -PathType Leaf)) { continue }
        $to = Join-Path $copyRoot ($file -replace '/', '\')
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $to))
        [IO.File]::Copy($from, $to, $true)
    }
    Invoke-CopyGit $copyRoot @('init', '-q')
    Invoke-CopyGit $copyRoot @('config', 'core.autocrlf', 'false')
    Invoke-CopyGit $copyRoot @('add', '-A')
    Invoke-CopyGit $copyRoot @('-c', 'user.name=mutants', '-c', 'user.email=mutants', '-c', 'commit.gpgsign=false', 'commit', '-q', '-m', 'The copy of the mutants run')
    $plantedFile = Join-Path $copyRoot ($Relative -replace '/', '\')

    $slots = @()
    $slot = -1
    $withinRun = [bool]$env:AXKIT_TEST_RUN
    if (-not $withinRun) {
        $slots = [System.Threading.Mutex[]]@(1..$testRuns | ForEach-Object { New-Object System.Threading.Mutex($false, ('AxKit.TestRun.' + $_)) })
        $slotNames = @(1..$testRuns | ForEach-Object { Get-TestSlotName $_ })
        $slotHolder = New-LockHolder 'mutants.ps1' $root
    }
    $said = ''
    try {
        if (-not $withinRun) {
            $slot = Wait-AnyLock $slots ([TimeSpan]::Zero) $slotNames $slotHolder
            if ($slot -lt 0) {
                Write-Host "Waiting for a test run on this computer to end: $testRuns test runs go on at once."
                $slot = Wait-AnyLock $slots ([TimeSpan]::FromMinutes(180)) $slotNames $slotHolder
                if ($slot -lt 0) { return [pscustomobject]@{ Verdicts = $verdicts; Said = 'no test run on this computer ended within 180 minutes.' } }
            }
        }
        if ($runnerPath -eq '') {
            foreach ($project in $projects) {
                $broken = Build-CopyProject $copyRoot $project
                if ($broken) { return [pscustomobject]@{ Verdicts = $verdicts; Said = $broken } }
            }
        }
        $clean = Invoke-CopyClasses $copyRoot $resultsFolder $Running $runnerPath
        if ($clean.Said) { $said = $clean.Said }
        elseif ($clean.Failed.Count -gt 0) { $said = "the classes fail without a fault: $((@($clean.Failed) | Select-Object -First 3) -join ', ')." }
        else {
            $saved = [IO.File]::ReadAllBytes($plantedFile)
            $marked = $saved.Length -ge 3 -and $saved[0] -eq 0xEF -and $saved[1] -eq 0xBB -and $saved[2] -eq 0xBF
            $skip = if ($marked) { 3 } else { 0 }
            $utf8 = New-Object Text.UTF8Encoding($false)
            $text = $utf8.GetString($saved, $skip, $saved.Length - $skip)
            foreach ($mutant in $Mutants) {
                $why = ''
                try {
                    # The mutant planted: its line's first place replaced, the file's mark kept.
                    $at = $text.IndexOf($mutant.Find, [StringComparison]::Ordinal)
                    if ($at -lt 0) { throw "$Relative does not hold the line to replace" }
                    $written = $utf8.GetBytes($text.Substring(0, $at) + $mutant.Put + $text.Substring($at + $mutant.Find.Length))
                    if ($marked) { $written = [byte[]](@(0xEF, 0xBB, 0xBF) + $written) }
                    [IO.File]::WriteAllBytes($plantedFile, $written)
                    Invoke-CopyGit $copyRoot @('add', '-A')
                    if ($isCode -and $runnerPath -eq '') {
                        foreach ($project in $projects) { $broken = Build-CopyProject $copyRoot $project; if ($broken) { throw $broken } }
                    }
                    $result = Invoke-CopyClasses $copyRoot $resultsFolder $Running $runnerPath
                    if ($result.Said) { $why = $result.Said }
                    elseif ($result.Failed.Count -gt 0) { $verdicts[$mutant.Id] = [pscustomobject]@{ Verdict = 'killed'; Words = (@($result.Failed) | Select-Object -First 2) -join ', ' } }
                    else { $verdicts[$mutant.Id] = [pscustomobject]@{ Verdict = 'survived'; Words = 'every test passed with the mutant planted' } }
                } catch { $why = "$($_.Exception.Message)" }
                finally {
                    [IO.File]::WriteAllBytes($plantedFile, $saved)
                    try { Invoke-CopyGit $copyRoot @('add', '-A') } catch { }
                    if ($isCode -and $runnerPath -eq '') { foreach ($project in $projects) { [void](Build-CopyProject $copyRoot $project) } }
                }
                if ($why) { $verdicts[$mutant.Id] = [pscustomobject]@{ Verdict = 'not tried'; Words = $why } }
            }
        }
    } finally {
        if ($slot -ge 0) { Remove-LockHolder $slotNames[$slot]; $slots[$slot].ReleaseMutex() }
        $slots | ForEach-Object { $_.Dispose() }
        if ($runnerPath -eq '') { & dotnet build-server shutdown 2>&1 | Out-Null }
        Remove-Item -LiteralPath $runFolder -Recurse -Force -ErrorAction SilentlyContinue
    }
    return [pscustomobject]@{ Verdicts = $verdicts; Said = $said }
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
    if ($relative.StartsWith('tests/', [StringComparison]::OrdinalIgnoreCase)) { Write-Host "$relative lies under tests/: a fault lies in what the tests hold, never in the tests."; return 1 }
    $tried = Invoke-InCopy $relative $running $mutants
    $verdicts = $tried.Verdicts
    if ($verdicts.Count -eq 0) {
        Write-Host "Not tried: $($tried.Said)"
        Write-Host "The mutants of $relative could not be tried."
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
    $gitFolder = Join-Path $root '.git'
    if (Test-Path -LiteralPath $gitFolder -PathType Container) { [IO.File]::WriteAllText((Join-Path $gitFolder 'axkit-round-mutants'), '') }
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
