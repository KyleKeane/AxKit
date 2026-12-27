<#
.SYNOPSIS
Plants, for each check that holds a rule, the smallest fault that breaks the rule in a copy of the repository and
shows that the check fails on it; or, with -Check, holds the record of the planted faults to the map of the rules.

.DESCRIPTION
A check that reads the repository can pass by looking at nothing: a pattern that no longer matches a file, a folder
that moved, a list that became empty. Phase 3 leans on every check as its proof, and a check nobody has seen fail is
no lock (docs/axKit/plan.md, phase 2, lock 3). The record is docs\axKit\planted-faults.json: for each holder that
tools\rules.ps1 -List names (care aside), the fault and the failure the holder must show, and whether it is proved
by this run, was seen once by hand, or was never yet seen fail, with the reason. It holds the rule "procedure" of
docs\axKit\rules.json.

The whole run (no -Check) is slow (measured 2026-12-21: 43 minutes for its first 114 faults): it belongs to the release (docs/axKit/process.json, the moment "release")
and never to a commit or a push. It copies the repository's files (git ls-files, tracked and new, ignored ones aside)
into a run folder under %TEMP% (tools\run-folder.ps1), makes the copy a git repository of its own, and for each entry
whose proof is "run":
  - plants the fault in the copy: each change to one file, "find" and "put" (the first find replaced; a find that is
    not there refuses the run before it starts, as -Check does, and fails the entry, never passes it, should the copy
    still lack it), "append", "write" (a whole file) or "remove";
  - runs the holder against the copy: a test class through dotnet test in the copy (its project built there once,
    again only for a fault marked "build", in code the tests run rather than read), on a desktop of its own
    (tools\own-desktop.ps1); a script with its arguments (-Check unless "args" says otherwise); a hook with the call
    of "input" on its input; a row of the guard with each of its refused examples (tools\hooks\claude-guard.json), run
    through the copy's guard;
  - passes when the holder fails as expected: the test named in "expect" failed, or the output holds the text of
    "expect"; and fails when the holder passes, fails without its fault (each holder is run once on the copy as it is,
    first), or fails another way (a build that breaks, another test);
  - puts the copy's files back as they were.
The checkout itself is never written, not even for a moment: every path is held inside the copy, and the copy is
removed at the end. The run takes one of the computer's test-run slots, as test.ps1 does (the locks
AxKit.TestRun.<n>, tools\AxAutomate\RunLock.cs), so that it never runs beside two others. One line for each entry,
then the counts and the time; exit 1 when an entry to be proved was not.

  -Rule <id>       the entries of one rule
  -Holder <words>  the entries whose holder's name holds one of the words (several with commas)

-Check runs nothing and builds nothing: it holds the record to tools\rules.ps1 -List, both ways (every holder has
its entry, every entry names a holder that exists, none is written twice), and each entry to its form (a proof of
run, by hand or not yet; a reason for each but run; a fault and an expectation where the kind needs one; no proof
by run for a file of the build or a workflow of GitHub), and each fault of a proof by run to the repository as it is,
so that a fault whose text was edited away is found at the commit and not an hour into a release: every find is in
its file, every file to append to or remove is there (a find held more than once is named, with the line of the first,
the one the run replaces). Its last line is the count, "<n> checks, <r> proved by a run, <h> by hand, <y> not yet".
tools\pages.ps1 runs it among the quick checks. The script stays ASCII.

-Try <file> plants one fault that is in no record yet: the file holds one entry in the record's own form (rule,
holder, expect, fault, and build, args or input where its kind needs them; proof is run when it says none), held to
the map and to the repository as -Check holds an entry (its holder given for its rule, every find in its file), then
planted in the copy and run as the whole run runs an entry, alone; the record itself is neither read for it nor
written. When the holder fails as expected, the last line gives the entry as JSON for the record. It is the form for a
fault tried by hand (the inventory of the errors of 2026-12-23: a planted fault tried by hand each time) and for a
builder's new check, whose entry is handed over as that file, as data, since a builder changes no shared record.

The test proofs (docs\axKit\test-proofs.json, tools\test-proofs.ps1; the rule "tests-real"): each entry names test
methods, "<Project>.Tests/<Class>.<Method>", and a fault in the same form, planted outside tests/. This script is the
one reader and planter of a fault, for both tables:
  - the whole run (no -Rule, -Holder, -Try or -Proofs) runs every entry of test-proofs.json after the record's, one
    line for each, keyed by the entry's tests (and its why), so that every fact a test-proofs entry names is proved at
    every release, not only the one fact of a holder's entry;
  - -Proofs <file> runs the entries of that file alone (a table, or one entry; the record is neither read nor run):
    the form tools\test-proofs.ps1 -Try uses;
  - -Proofs <file> -Check runs nothing: each fault of the file held to the repository as -Check holds the record's
    (every find in its file, every file to append to or remove there); tools\test-proofs.ps1 -Check asks it;
  - -Check (of the record) runs tools\test-proofs.ps1 -Check as well, and fails when it fails, so that the table is
    held among the quick checks.
A proof entry is run as a test holder is: its project built in the copy once (again for an entry marked "build"),
its tests run without the fault first, then with it; it passes only when every test it names passed without the
fault and failed with it (a theory fails when one of its cases fails).

-Record <file> and -Copy are for this script's own tests (PlantedFaultsScriptTests): another record, and the run
folder kept and named at the end.

.EXAMPLE
  .\tools\planted-faults.ps1 -Check                    the record against the map of the rules
  .\tools\planted-faults.ps1 -Holder SecondWindowTests one holder's faults planted and run
  .\tools\planted-faults.ps1 -Try $env:TEMP\axkit-work\fault-handkey.json   one fault from a file, tried alone
  .\tools\planted-faults.ps1                           every fault and every test proof, at a release (most of an hour)
  .\tools\planted-faults.ps1 -Proofs $env:TEMP\axkit-work\proofs.json   a file's test proofs planted and run

.ROLE
  Group: check
  For: coordinator, scripts
  Example: .\tools\planted-faults.ps1 -Holder SecondWindowTests
#>
[CmdletBinding()]
param([switch]$Check, [string]$Rule = '', [string[]]$Holder = @(), [string]$Record = '', [switch]$Copy, [string]$Try = '', [string]$Proofs = '')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $root 'tools\ordinal.ps1')

$recordPath = if ($Record -ne '') { [IO.Path]::GetFullPath($Record) } else { Join-Path $root 'docs\axKit\planted-faults.json' }
# -Proofs: the entries of a test-proofs file alone; the record is neither read nor run.
$proofsAlone = $Proofs -ne ''
if ($proofsAlone -and $Try -ne '') { Write-Host 'Give -Proofs or -Try: -Proofs runs the entries of a test-proofs file, -Try one entry of the record''s form.'; exit 2 }
$data = $null
$entries = @()
if (-not $proofsAlone) {
    $data = [IO.File]::ReadAllText($recordPath, [Text.Encoding]::UTF8) | ConvertFrom-Json
    $entries = @($data.entries)
}

# The test proofs: with -Proofs the file given, in the whole run every entry of docs\axKit\test-proofs.json; each is
# marked as a proof, so that the run knows it from a holder's entry.
$proofsPath = ''
if ($proofsAlone) {
    if (-not (Test-Path -LiteralPath $Proofs -PathType Leaf)) { Write-Host "No file $Proofs with the test proofs."; exit 2 }
    $proofsPath = [IO.Path]::GetFullPath($Proofs)
} elseif (-not $Check -and $Try -eq '' -and $Rule -eq '' -and $Holder.Count -eq 0) {
    $proofsPath = Join-Path $root 'docs\axKit\test-proofs.json'
    if (-not (Test-Path -LiteralPath $proofsPath -PathType Leaf)) { $proofsPath = '' }
}
$proofEntries = @()
if ($proofsPath) {
    try { $proofDocument = [IO.File]::ReadAllText($proofsPath, [Text.Encoding]::UTF8) | ConvertFrom-Json }
    catch { Write-Host "The file $proofsPath does not read as JSON: $($_.Exception.Message)"; exit 2 }
    if ($null -ne $proofDocument.PSObject.Properties['entries']) { $proofEntries = @(@($proofDocument.entries) | Where-Object { $null -ne $_ }) }
    else { $proofEntries = @($proofDocument) }
    foreach ($proof in $proofEntries) { $proof | Add-Member -NotePropertyName isTestProof -NotePropertyValue $true -Force }
}

# A proof's tests: "<Project>/<Class>.<Method>" each, read into Project, Class, Method and Name.
function Get-ProofTests($Entry) {
    $names = @()
    if ($null -ne $Entry.PSObject.Properties['test']) { $names += @($Entry.test) }
    if ($null -ne $Entry.PSObject.Properties['tests']) { $names += @($Entry.tests) }
    return @($names | ForEach-Object { "$_".Trim() } | Where-Object { $_ -match '^[^/]+/\w+\.\w+$' } | ForEach-Object {
        $rest = $_.Split('/')[1]
        [pscustomobject]@{ Project = $_.Split('/')[0]; Class = $rest.Split('.')[0]; Method = $rest.Split('.')[1]; Name = $_ }
    })
}

# A proof's label in the run's lines: its tests, then its why, so that one test's entries for several behaviours each
# have a line of their own.
function Get-ProofLabel($Entry) {
    $names = @()
    if ($null -ne $Entry.PSObject.Properties['test']) { $names += @($Entry.test) }
    if ($null -ne $Entry.PSObject.Properties['tests']) { $names += @($Entry.tests) }
    return "test-proof $((@($names | ForEach-Object { "$_".Trim() } | Where-Object { $_ })) -join ', ') ($($Entry.why))"
}

# -Try: one entry read from a file, in the record's own form, planted and run alone; the record is not read for it.
$tryEntry = $null
if ($Try -ne '') {
    if ($Check) { Write-Host 'Give -Try alone: it plants one fault from a file, and -Check plants none.'; exit 2 }
    if (-not (Test-Path -LiteralPath $Try -PathType Leaf)) { Write-Host "No file $Try with the entry to try."; exit 2 }
    try { $tryEntry = [IO.File]::ReadAllText([IO.Path]::GetFullPath($Try), [Text.Encoding]::UTF8) | ConvertFrom-Json }
    catch { Write-Host "The file $Try does not read as JSON: $($_.Exception.Message)"; exit 2 }
    if ($null -ne $tryEntry.PSObject.Properties['entries']) { Write-Host "The file $Try holds a record: give one entry alone, { ""rule"", ""holder"", ""expect"", ""fault"" }."; exit 2 }
    if ($null -eq $tryEntry.PSObject.Properties['proof']) { $tryEntry | Add-Member -NotePropertyName proof -NotePropertyValue 'run' }
    $entries = @($tryEntry)
}

# An entry's changes: none when it has no fault (a row of the guard, a hook given its input).
function Get-Changes($Entry) {
    if ($null -eq $Entry.PSObject.Properties['fault']) { return @() }
    return @(@($Entry.fault) | Where-Object { $null -ne $_ })
}

# ---- the record against the map of the rules ----
# The holders, from the map: "<rule><tab><kind><tab><holder>", care aside (no fault can be planted in care).
# The test proofs alone need no map: they name test methods, not holders.
$kindOf = @{}
$pairs = @{}
if (-not $proofsAlone) {
    foreach ($line in @(& (Join-Path $root 'tools\rules.ps1') -List)) {
        $parts = "$line".Split("`t")
        if ($parts.Count -ne 3) { continue }
        if ($parts[1] -eq 'care') { continue }
        $kindOf[$parts[2]] = $parts[1]
        $pairs["$($parts[0])`t$($parts[2])"] = $true
    }
    if ($pairs.Count -eq 0) {
        Write-Host 'tools\rules.ps1 -List named no holder: the record cannot be held to the map.'
        exit 1
    }
}

# An entry's changes held to the repository as it is, in their order, as the run would make them (a change reads the
# file as the changes before it in the same entry left it): a find that the file does not hold, a file to append to or
# remove that is not there. A find held more than once comes back as a note ("note: ..."), never a problem: the run
# replaces the first, and the note says on which line. Cheap: it reads the files and builds nothing.
function Get-ChangeProblems([string]$Name, $Entry) {
    $said = New-Object System.Collections.Generic.List[string]
    $texts = @{}
    foreach ($change in @(Get-Changes $Entry)) {
        $file = "$($change.file)"
        if (-not $file.Trim() -or $file.Contains('..') -or [IO.Path]::IsPathRooted($file)) { continue }
        $key = $file.Replace('\', '/').ToLowerInvariant()
        if (-not $texts.ContainsKey($key)) {
            $path = Join-Path $root ($file -replace '/', '\')
            $texts[$key] = if (Test-Path -LiteralPath $path -PathType Leaf) { [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8) } else { $null }
        }
        $text = $texts[$key]
        if ($null -ne $change.PSObject.Properties['write']) { $texts[$key] = "$($change.write)"; continue }
        if ($null -eq $text) { $said.Add("$Name changes $file, which is not in the repository: write the entry's fault for the file as it is now, or make the entry 'not yet' with the reason."); continue }
        if ($null -ne $change.PSObject.Properties['remove']) { $texts[$key] = $null; continue }
        if ($null -ne $change.PSObject.Properties['append']) { $texts[$key] = $text + "$($change.append)"; continue }
        if ($null -eq $change.PSObject.Properties['find'] -or -not "$($change.find)") { continue }
        $find = "$($change.find)"
        $put = "$($change.put)"
        if ($text.Contains("`r`n")) { $find = $find.Replace("`r`n", "`n").Replace("`n", "`r`n"); $put = $put.Replace("`r`n", "`n").Replace("`n", "`r`n") }
        $at = $text.IndexOf($find, [StringComparison]::Ordinal)
        if ($at -lt 0) { $said.Add("$Name finds in $file a text it no longer holds, '$($change.find)': write the find as $file reads now, or make the entry 'not yet' with the reason."); continue }
        $count = 0
        $from = 0
        while (($from = $text.IndexOf($find, $from, [StringComparison]::Ordinal)) -ge 0) { $count++; $from += $find.Length }
        if ($count -gt 1) {
            $line = $text.Substring(0, $at).Split("`n").Count
            $said.Add("note: $Name finds '$($change.find)' $count times in ${file}: the run replaces the first, on line $line.")
        }
        $texts[$key] = $text.Substring(0, $at) + $put + $text.Substring($at + $find.Length)
    }
    return $said.ToArray()
}

# An entry's changes held to their form: a fault, each change to a path from the top in one way. The record's entries
# and the test proofs are held by this one reading.
function Get-ChangeForm([string]$Name, $Entry) {
    $said = New-Object System.Collections.Generic.List[string]
    if (@(Get-Changes $Entry).Count -eq 0) { $said.Add("$Name has no fault.") }
    foreach ($change in @(Get-Changes $Entry)) {
        $file = "$($change.file)"
        if (-not $file.Trim() -or $file.Contains('..') -or [IO.Path]::IsPathRooted($file)) { $said.Add("$Name changes the file '$file': a path from the repository's top, without '..'."); continue }
        $ways = @(@('find', 'append', 'write', 'remove') | Where-Object { $null -ne $change.PSObject.Properties[$_] })
        if ($ways.Count -ne 1) { $said.Add("$Name changes $file in $($ways.Count) ways: one of find (with put), append, write and remove.") }
        if ($ways -contains 'find' -and ($null -eq $change.PSObject.Properties['put'] -or -not "$($change.find)")) { $said.Add("$Name finds an empty text or puts nothing in $file.") }
    }
    return $said.ToArray()
}

$problems = New-Object System.Collections.Generic.List[string]
$notes = New-Object System.Collections.Generic.List[string]
if ($null -eq $tryEntry -and -not $proofsAlone -and -not "$($data.about)".Trim()) { $problems.Add('The record has no about.') }
$seen = @{}
foreach ($entry in $entries) {
    $name = "$($entry.rule) / $($entry.holder)"
    $key = "$($entry.rule)`t$($entry.holder)"
    if ($seen.ContainsKey($key)) { $problems.Add("$name is written twice.") }
    $seen[$key] = $true
    if (-not $pairs.ContainsKey($key)) { $problems.Add("$name names a holder that tools\rules.ps1 -List does not give for that rule: take the entry away, or correct its rule or holder."); continue }
    $kind = $kindOf["$($entry.holder)"]
    $proof = "$($entry.proof)"
    if (@('run', 'by hand', 'not yet') -notcontains $proof) { $problems.Add("$name has the proof '$proof': it is run, by hand or not yet."); continue }
    if ($proof -ne 'run') {
        if (-not "$($entry.why)".Trim()) { $problems.Add("$name is '$proof' and says no why.") }
        continue
    }
    if (@('file', 'github') -contains $kind) { $problems.Add("$name is a $kind, which this script cannot run: its proof is by hand or not yet."); continue }
    if ($kind -eq 'guard') { continue }
    if (-not "$($entry.expect)".Trim()) { $problems.Add("$name has no expect: the test that must fail, or the text the holder must print.") }
    foreach ($said in @(Get-ChangeProblems $name $entry)) { if ($said.StartsWith('note: ')) { $notes.Add($said.Substring(6)) } else { $problems.Add($said) } }
    if ($kind -eq 'hook') {
        if ($null -eq $entry.input) { $problems.Add("$name is a hook and has no input, the call it reads.") }
        continue
    }
    foreach ($said in @(Get-ChangeForm $name $entry)) { $problems.Add($said) }
}
foreach ($key in @(Sort-Ordinal @($pairs.Keys))) {
    if ($null -ne $tryEntry -or $proofsAlone) { break }
    if (-not $seen.ContainsKey($key)) { $problems.Add("$($key.Replace("`t", ' / ')) has no entry in the record: write its fault, or 'not yet' with the reason.") }
}
if ($null -ne $tryEntry -and "$($tryEntry.proof)" -ne 'run') { $problems.Add("The entry to try has the proof '$($tryEntry.proof)': an entry is tried only to be run.") }
# The test proofs' faults, held to the repository as the record's are (their form and tests are tools\test-proofs.ps1's).
foreach ($proof in $proofEntries) {
    $name = Get-ProofLabel $proof
    if (@(Get-ProofTests $proof).Count -eq 0) { $problems.Add("$name names no test as <Project>.Tests/<Class>.<Method>.") }
    foreach ($said in @(Get-ChangeForm $name $proof)) { $problems.Add($said) }
    foreach ($said in @(Get-ChangeProblems $name $proof)) { if ($said.StartsWith('note: ')) { $notes.Add($said.Substring(6)) } else { $problems.Add($said) } }
}
if ($proofsAlone -and -not $Check -and $proofEntries.Count -eq 0) { $problems.Add("$Proofs holds no test proof to run.") }
# The quick checks hold the table of test proofs through this check: tools\test-proofs.ps1 -Check, its own lines.
$proofsHeld = ''
if ($Check -and -not $proofsAlone -and $Record -eq '') {
    $proofScript = Join-Path $root 'tools\test-proofs.ps1'
    if (-not (Test-Path -LiteralPath $proofScript -PathType Leaf)) { $problems.Add('tools\test-proofs.ps1 is not there: the table of test proofs is held by it.') }
    else {
        $ErrorActionPreference = 'Continue'
        $proofLines = @(& (Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe') -NoProfile -ExecutionPolicy Bypass -File $proofScript -Check 2>&1 | ForEach-Object { "$_" } | Where-Object { $_.Trim() })
        $proofCode = $LASTEXITCODE
        $ErrorActionPreference = 'Stop'
        if ($proofCode -ne 0) { foreach ($line in $proofLines) { $problems.Add("test-proofs: $line") } }
        elseif ($proofLines.Count -gt 0) { $proofsHeld = $proofLines[-1] }
    }
}
$notes | ForEach-Object { Write-Host $_ }
$heldLeaf = if ($proofsAlone) { Split-Path -Leaf $proofsPath } else { Split-Path -Leaf $recordPath }
if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host $_ }
    Write-Host "$heldLeaf does not hold: $($problems.Count) thing(s) to correct."
    exit 1
}
if ($proofsAlone -and $Check) {
    Write-Host "$heldLeaf holds: $($proofEntries.Count) test proof(s), every fault where its file has it."
    exit 0
}
$byProof = @{ 'run' = 0; 'by hand' = 0; 'not yet' = 0 }
foreach ($entry in $entries) { $byProof["$($entry.proof)"]++ }
if ($Check) {
    if ($proofsHeld) { Write-Host $proofsHeld }
    Write-Host "$(Split-Path -Leaf $recordPath) holds: $($entries.Count) entries for the holders of the rules, $($byProof['run']) proved by the whole run, $($byProof['by hand']) by hand, $($byProof['not yet']) not yet proved."
    # The count for the close of phase 2 (docs/axKit/plan.md): one check is one entry, a holder for one rule.
    Write-Host "$($entries.Count) checks, $($byProof['run']) proved by a run, $($byProof['by hand']) by hand, $($byProof['not yet']) not yet"
    exit 0
}

# ---- the run ----
. (Join-Path $root 'tools\own-desktop.ps1')
# The tests are built and run in the Test build, as test.ps1 runs them (tools\build-kind.ps1).
. (Join-Path $root 'tools\build-kind.ps1')
. (Join-Path $root 'tools\run-folder.ps1')
. (Join-Path $root 'tools\test-slot.ps1')
$started = Get-Date
# -Holder takes several words, each a holder's (a list through powershell.exe -File comes as one text with commas).
$words = @($Holder | ForEach-Object { "$_" -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$chosen = @($entries | Where-Object {
    $name = "$($_.holder)"
    ($Rule -eq '' -or "$($_.rule)" -eq $Rule) -and ($words.Count -eq 0 -or @($words | Where-Object { $name -like "*$_*" }).Count -gt 0)
})
if ($chosen.Count -eq 0 -and $proofEntries.Count -eq 0) { Write-Host 'No entry of the record is chosen.'; exit 1 }

$runFolder = Get-RunFolder $root 'axkit-planted'
$copyRoot = Join-Path $runFolder 'axkit'
$fullRoot = [IO.Path]::GetFullPath($root).TrimEnd('\') + '\'
if (([IO.Path]::GetFullPath($copyRoot) + '\').StartsWith($fullRoot, [StringComparison]::OrdinalIgnoreCase) -or $fullRoot.StartsWith([IO.Path]::GetFullPath($runFolder) + '\', [StringComparison]::OrdinalIgnoreCase)) {
    Write-Host "The run folder $runFolder and the checkout overlap: nothing is run."
    exit 1
}

# One program run to its end or its limit: exit code and output (its errors after it), with what it reads on its input.
# Unmarked: a contributor's marks (AXKIT_CONTRIBUTOR, AXDEV_ROLE, tools\contributor.ps1) are taken out of the program's
# environment, so that a guard run inside a contributor's session judges the examples as their own callers, as
# GuardTests does.
function Invoke-Program([string]$File, [string[]]$Arguments, [string]$Folder, [string]$Given, [int]$Seconds, [bool]$Unmarked = $false) {
    $start = New-Object System.Diagnostics.ProcessStartInfo
    if ($Unmarked) {
        [void]$start.EnvironmentVariables.Remove('AXKIT_CONTRIBUTOR')
        [void]$start.EnvironmentVariables.Remove('AXDEV_ROLE')
    }
    $line = (@($Arguments) | ForEach-Object { ConvertTo-CommandLineArgument $_ }) -join ' '
    $inputFile = ''
    if ($Given) {
        # The input from a file, as bytes of UTF-8 without a mark, through cmd's redirection: the writer that Windows
        # PowerShell's .NET puts on a program's input writes the mark of its encoding as it is made, and a hook that
        # cannot read its call lets it pass (measured 2026-12-21: the PowerShell hook let through a call it refuses
        # from Claude Code, which sends no mark).
        $inputFile = Join-Path $runFolder ('input-' + [Guid]::NewGuid().ToString('N') + '.json')
        [IO.File]::WriteAllBytes($inputFile, (New-Object Text.UTF8Encoding($false)).GetBytes($Given))
        $start.FileName = Join-Path $env:SystemRoot 'System32\cmd.exe'
        $start.Arguments = '/d /s /c "' + (ConvertTo-CommandLineArgument $File) + ' ' + $line + ' < "' + $inputFile + '""'
    } else {
        $start.FileName = $File
        $start.Arguments = $line
    }
    $start.WorkingDirectory = $Folder
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardInput = -not $Given
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.StandardOutputEncoding = [Text.Encoding]::UTF8
    $start.StandardErrorEncoding = [Text.Encoding]::UTF8
    $process = [Diagnostics.Process]::Start($start)
    $output = $process.StandardOutput.ReadToEndAsync()
    $errors = $process.StandardError.ReadToEndAsync()
    if (-not $Given) { $process.StandardInput.Close() }
    if (-not $process.WaitForExit($Seconds * 1000)) {
        & taskkill.exe /T /F /PID $process.Id 2>&1 | Out-Null
        return [pscustomobject]@{ Code = -1; Output = "did not end within $Seconds seconds"; Error = '' }
    }
    $process.WaitForExit()
    return [pscustomobject]@{ Code = $process.ExitCode; Output = $output.Result; Error = $errors.Result }
}

function Invoke-Git([string[]]$Arguments) {
    $result = Invoke-Program 'git' (@('-C', $copyRoot) + $Arguments) $copyRoot '' 300
    if ($result.Code -ne 0) { throw "git $($Arguments -join ' ') in the copy failed: $($result.Error)" }
}

# A file of the copy by its path from the top: held inside the copy, never anywhere else.
function Get-CopyPath([string]$Relative) {
    if (-not $Relative.Trim() -or $Relative.Contains('..') -or [IO.Path]::IsPathRooted($Relative)) { throw "the path '$Relative' is not one from the repository's top" }
    $full = [IO.Path]::GetFullPath((Join-Path $copyRoot ($Relative -replace '/', '\')))
    if (-not $full.StartsWith([IO.Path]::GetFullPath($copyRoot) + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "the path '$Relative' leaves the copy" }
    return $full
}

# The fault planted: the files' bytes as they were come back, to be put back after the run; a change that cannot be
# made throws, and what was planted before it is put back by the caller from what was saved so far.
function Set-Fault($Entry, $Saved) {
    $utf8 = New-Object Text.UTF8Encoding($false)
    foreach ($change in @(Get-Changes $Entry)) {
        $path = Get-CopyPath "$($change.file)"
        $exists = Test-Path -LiteralPath $path -PathType Leaf
        if (-not $Saved.ContainsKey($path)) {
            if ($exists) { $Saved[$path] = [IO.File]::ReadAllBytes($path) } else { $Saved[$path] = $null }
        }
        if ($null -ne $change.PSObject.Properties['remove']) {
            if (-not $exists) { throw "the fault cannot be applied: $($change.file) is not there to remove" }
            Remove-Item -LiteralPath $path -Force
            continue
        }
        if ($null -ne $change.PSObject.Properties['write']) {
            [void][IO.Directory]::CreateDirectory((Split-Path -Parent $path))
            [IO.File]::WriteAllText($path, "$($change.write)", $utf8)
            continue
        }
        if (-not $exists) { throw "the fault cannot be applied: $($change.file) is not there" }
        $bytes = [IO.File]::ReadAllBytes($path)
        $marked = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
        $text = $utf8.GetString($bytes, $(if ($marked) { 3 } else { 0 }), $bytes.Length - $(if ($marked) { 3 } else { 0 }))
        $crlf = $text.Contains("`r`n")
        if ($null -ne $change.PSObject.Properties['append']) {
            $added = "$($change.append)"
            if ($crlf) { $added = $added.Replace("`r`n", "`n").Replace("`n", "`r`n") }
            $text = $text + $added
        } else {
            $find = "$($change.find)"
            $put = "$($change.put)"
            if ($crlf) { $find = $find.Replace("`r`n", "`n").Replace("`n", "`r`n"); $put = $put.Replace("`r`n", "`n").Replace("`n", "`r`n") }
            $at = $text.IndexOf($find, [StringComparison]::Ordinal)
            if ($at -lt 0) { throw "the fault cannot be applied: $($change.file) does not hold the text to replace, '$($change.find)'" }
            $text = $text.Substring(0, $at) + $put + $text.Substring($at + $find.Length)
        }
        $written = $utf8.GetBytes($text)
        if ($marked) { $written = [byte[]](@(0xEF, 0xBB, 0xBF) + $written) }
        [IO.File]::WriteAllBytes($path, $written)
    }
}

function Restore-Fault($Saved) {
    foreach ($path in @($Saved.Keys)) {
        $bytes = $Saved[$path]
        if ($null -eq $bytes) { if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force } }
        else { [void][IO.Directory]::CreateDirectory((Split-Path -Parent $path)); [IO.File]::WriteAllBytes($path, [byte[]]$bytes) }
    }
}

# ---- what each kind of holder is, run against the copy ----
$powershell = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'

function Get-ScriptArguments($Entry) {
    if ($null -ne $Entry.PSObject.Properties['args']) { return [string[]]@($Entry.args) }
    return [string[]]@('-Check')
}

function Invoke-Script($Entry) {
    $script = Get-CopyPath "$($Entry.holder)"
    $result = Invoke-Program $powershell (@('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $script) + (Get-ScriptArguments $Entry)) $copyRoot '' 1800
    return [pscustomobject]@{ Code = $result.Code; Output = "$($result.Output)`n$($result.Error)" }
}

function Invoke-Hook($Entry) {
    $hook = Get-CopyPath "$($Entry.holder)"
    $call = $Entry.input | ConvertTo-Json -Depth 8 -Compress
    $result = Invoke-Program $powershell @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $hook) $copyRoot $call 120
    return [pscustomobject]@{ Code = $result.Code; Output = "$($result.Output)`n$($result.Error)" }
}

# A row of the guard: each refused example of the copy's table, filled in as GuardTests fills it, must be refused by
# that row (exit 2 and the row's mark), or asked (its mark in the decision) for a row that asks the maintainer.
$places = $null
function Get-Places {
    if ($null -ne $script:places) { return $script:places }
    $made = Join-Path $runFolder 'places'
    foreach ($one in @(@('main', 'refs/heads/main'), @('branch', 'refs/heads/work'))) {
        [void][IO.Directory]::CreateDirectory((Join-Path $made "$($one[0])\.git"))
        [IO.File]::WriteAllText((Join-Path $made "$($one[0])\.git\HEAD"), "ref: $($one[1])`n")
    }
    $script:places = [ordered]@{
        'repo' = $copyRoot; 'beside' = (Split-Path -Parent $copyRoot); 'temp' = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
        'appdata' = [Environment]::GetFolderPath('ApplicationData'); 'localappdata' = [Environment]::GetFolderPath('LocalApplicationData')
        'documents' = [Environment]::GetFolderPath('MyDocuments'); 'profile' = [Environment]::GetFolderPath('UserProfile')
        'mainrepo' = (Join-Path $made 'main'); 'branchrepo' = (Join-Path $made 'branch')
    }
    return $script:places
}

function Invoke-GuardRow($Entry) {
    $table = [IO.File]::ReadAllText((Get-CopyPath 'tools/hooks/claude-guard.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
    $row = @($table.rows | Where-Object { "$($_.id)" -eq "$($Entry.holder)" })
    if ($row.Count -ne 1) { return [pscustomobject]@{ Proved = $false; Said = "the copy's guard has no row $($Entry.holder)" } }
    $filled = Get-Places
    $mark = "($($Entry.holder))"
    $asks = "$($row[0].decision)" -eq 'ask'
    $count = 0
    foreach ($example in @($row[0].refused)) {
        $toolInput = [ordered]@{}
        foreach ($field in 'command', 'file_path', 'notebook_path', 'new_source', 'path', 'pattern', 'glob', 'subagent_type', 'prompt') {
            if ($null -eq $example.PSObject.Properties[$field]) { continue }
            $text = "$($example.$field)"
            foreach ($place in $filled.Keys) { $text = $text.Replace('{' + $place + '}', $filled[$place]) }
            if (@('file_path', 'notebook_path', 'path') -contains $field) { $text = $text.Replace('/', '\') }
            $toolInput[$field] = $text
        }
        $cwd = $copyRoot
        if ($null -ne $example.PSObject.Properties['cwd']) { $cwd = "$($example.cwd)"; foreach ($place in $filled.Keys) { $cwd = $cwd.Replace('{' + $place + '}', $filled[$place]) } }
        $call = [ordered]@{ session_id = 'planted-faults'; hook_event_name = 'PreToolUse'; permission_mode = 'default'; cwd = $cwd; tool_name = "$($example.tool)"; tool_input = $toolInput; tool_use_id = 'toolu_planted_faults' }
        $subagent = $null -ne $example.PSObject.Properties['agent_type']
        if ($subagent) { $call['agent_id'] = 'agent-planted-faults'; $call['agent_type'] = "$($example.agent_type)" }
        $result = Invoke-Program $powershell @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Get-CopyPath 'tools/hooks/claude-guard.ps1')) $copyRoot ($call | ConvertTo-Json -Depth 6 -Compress) 120 $true
        $refused = if ($asks -and -not $subagent) { $result.Code -eq 0 -and "$($result.Output)".Contains('"permissionDecision":"ask"') -and "$($result.Output)".Contains($mark) }
            else { $result.Code -eq 2 -and "$($result.Error)".Contains($mark) }
        if (-not $refused) { return [pscustomobject]@{ Proved = $false; Said = "the example $($example | ConvertTo-Json -Depth 4 -Compress) passed the copy's guard: exit $($result.Code)" } }
        $count++
    }
    if ($count -eq 0) { return [pscustomobject]@{ Proved = $false; Said = 'the row has no refused example' } }
    return [pscustomobject]@{ Proved = $true; Said = "all $count of its refused examples refused" }
}

# A test class: dotnet test of its project in the copy, its tests alone, the failed tests' names read from the run's
# results file. The class is the holder's name after the project, up to a dot (a partial class's file,
# CommandMarkTests.Catalogue, is its class CommandMarkTests).
$testRun = if ($env:AXKIT_TEST_RUN) { $env:AXKIT_TEST_RUN } else { 'pf' + [Guid]::NewGuid().ToString('N').Substring(0, 8) }
$outerTestRun = $env:AXKIT_TEST_RUN
$built = @{}
$resultsFolder = Join-Path $runFolder 'results'
function Get-TestHolder([string]$Name) {
    $project = $Name.Split('/')[0]
    $class = $Name.Split('/')[1].Split('.')[0]
    return [pscustomobject]@{ Project = $project; Class = $class; File = "tests\$project\$project.csproj" }
}

function Build-TestProject([string]$Project) {
    $result = Invoke-Program 'dotnet' @('build', "tests\$Project\$Project.csproj", '--configuration', (Get-BuildKind 'play'), '--nologo', '-v', 'q') $copyRoot '' 3600
    if ($result.Code -ne 0) { return "the build of $Project in the copy failed: $((("$($result.Output)" -split "`n") | Where-Object { $_ -match 'error' } | Select-Object -First 3) -join ' | ')" }
    $script:built[$Project] = $true
    return ''
}

function Invoke-TestClasses([string]$Project, [string[]]$Classes) {
    return (Invoke-TestFilter $Project ((@($Classes) | ForEach-Object { "FullyQualifiedName~.$_." }) -join '|'))
}

# The test methods of the proofs given, by their class and name (a longer name that starts like one runs as well, and
# is not read).
function Invoke-TestMethods([string]$Project, $Tests) {
    return (Invoke-TestFilter $Project ((@($Tests) | ForEach-Object { "FullyQualifiedName~.$($_.Class).$($_.Method)" } | Select-Object -Unique) -join '|'))
}

# A test's outcome in a run: failed (one of its cases failed), passed (it ran and none failed) or absent.
function Get-TestOutcome($Run, $Test) {
    $pattern = '(^|\.)' + [regex]::Escape("$($Test.Class).$($Test.Method)") + '(\(|$)'
    if (@($Run.Failed | Where-Object { [regex]::IsMatch("$_", $pattern) }).Count -gt 0) { return 'failed' }
    if (@($Run.Passed | Where-Object { [regex]::IsMatch("$_", $pattern) }).Count -gt 0) { return 'passed' }
    return 'absent'
}

function Invoke-TestFilter([string]$Project, [string]$Filter) {
    $name = 'r' + [Guid]::NewGuid().ToString('N').Substring(0, 12) + '.trx'
    $filterText = $Filter
    Push-Location -LiteralPath $copyRoot
    try {
        $env:AXKIT_TEST_RUN = $testRun
        $lines = @(Invoke-OnOwnDesktop dotnet test "tests\$Project\$Project.csproj" --configuration (Get-BuildKind 'play') --no-build --nologo -v q --filter $filterText --logger "trx;LogFileName=$name" --results-directory $resultsFolder)
        $code = $LASTEXITCODE
    } finally {
        if ($outerTestRun) { $env:AXKIT_TEST_RUN = $outerTestRun } else { Remove-Item Env:AXKIT_TEST_RUN -ErrorAction SilentlyContinue }
        Pop-Location
    }
    $trx = Join-Path $resultsFolder $name
    $failed = New-Object System.Collections.Generic.List[string]
    $passed = New-Object System.Collections.Generic.List[string]
    $ran = 0
    if (Test-Path -LiteralPath $trx) {
        $xml = New-Object System.Xml.XmlDocument
        $xml.Load($trx)
        foreach ($result in @($xml.GetElementsByTagName('UnitTestResult'))) {
            $ran++
            if ($result.GetAttribute('outcome') -eq 'Failed') { $failed.Add($result.GetAttribute('testName')) }
            elseif ($result.GetAttribute('outcome') -eq 'Passed') { $passed.Add($result.GetAttribute('testName')) }
        }
        Remove-Item -LiteralPath $trx -Force
    }
    return [pscustomobject]@{ Code = $code; Ran = $ran; Failed = @($failed); Passed = @($passed); Lines = $lines }
}

# Whether the names of failed tests hold the test expected: "<class>.<expect>", a theory's cases with it.
function Test-Expected([string[]]$Failed, [string]$Class, [string]$Expect) {
    foreach ($one in @($Failed)) {
        if ($one.Contains(".$Class.$Expect")) { return $true }
    }
    return $false
}

# ---- the copy ----
Write-Host "Copying the repository into $copyRoot ..."
if (Test-Path -LiteralPath $runFolder) { Remove-Item -LiteralPath $runFolder -Recurse -Force }
[void][IO.Directory]::CreateDirectory($copyRoot)
$listed = Invoke-Program 'git' @('-C', $root, 'ls-files', '-z', '--cached', '--others', '--exclude-standard') $root '' 300
if ($listed.Code -ne 0) { Write-Host "git ls-files failed in the checkout: $($listed.Error)"; exit 1 }
$copied = 0
foreach ($relative in @("$($listed.Output)".Split([char]0) | Where-Object { $_ })) {
    $from = Join-Path $root ($relative -replace '/', '\')
    if (-not (Test-Path -LiteralPath $from -PathType Leaf)) { continue }
    $to = Get-CopyPath $relative
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $to))
    [IO.File]::Copy($from, $to, $true)
    $copied++
}
Invoke-Git @('init', '-q')
Invoke-Git @('config', 'core.autocrlf', 'false')
Invoke-Git @('add', '-A')
# One commit of the copy, for the checks that read a commit (the privacy scan reads HEAD where no remote is known); its
# identity is a name of the run's own and holds no address. Nothing of the copy is ever pushed: it has no remote.
Invoke-Git @('-c', 'user.name=planted-faults', '-c', 'user.email=planted-faults', '-c', 'commit.gpgsign=false', 'commit', '-q', '-m', 'The copy of the planted-faults run')
Write-Host "Copied $copied files."

# One of the computer's test-run slots, as test.ps1 takes it, for the whole run: it starts test runs one after the
# other, and a third run beside two others only slows them all (tools\AxAutomate\RunLock.cs). The count and the wait
# are tools\test-slot.ps1's (read in with the other helpers above), test.ps1's too. Started from within a test run
# (this script's own tests, under test.ps1), the run's slot is held already: a second would wait on itself while two
# runs go on, so none is made or taken.
$slots = @()
$slot = -1
$withinTestRun = [bool]$env:AXKIT_TEST_RUN
if (-not $withinTestRun) {
    $slots = [System.Threading.Mutex[]]@(1..$testRuns | ForEach-Object { New-Object System.Threading.Mutex($false, ('AxKit.TestRun.' + $_)) })
    # The slot taken keeps its holder file while held (tools\test-slot.ps1; tools\slots.ps1 prints them).
    $slotNames = @(1..$testRuns | ForEach-Object { Get-TestSlotName $_ })
    $slotHolder = New-LockHolder 'planted-faults.ps1' $root
}
try {
    if (-not $withinTestRun) { $slot = Wait-AnyLock $slots ([TimeSpan]::Zero) $slotNames $slotHolder }
    if (-not $withinTestRun -and $slot -lt 0) {
        Write-Host "Waiting for a test run on this computer to end: $testRuns test runs go on at once."
        $slot = Wait-AnyLock $slots ([TimeSpan]::FromMinutes(180)) $slotNames $slotHolder
        if ($slot -lt 0) { Write-Host 'Not run: no test run on this computer ended within 180 minutes.'; exit 1 }
    }

    $proved = 0
    $notProved = New-Object System.Collections.Generic.List[string]
    $skipped = 0
    $baseline = @{}
    # The order: what needs no build of the tests, then the test classes and the test proofs by project, a fault in
    # code that is built last of all, so that each such build follows the one before it.
    $ordered = @(Sort-Ordinal (@($chosen) + @($proofEntries)) {
        if ($_.isTestProof -eq $true) {
            $stage = if ($_.build -eq $true) { 3 } else { 2 }
            "{0}`t{1}`t{2}" -f $stage, (Get-ProofLabel $_), 'proof'
        } else {
            $kind = $kindOf["$($_.holder)"]
            $stage = if ("$($_.proof)" -ne 'run') { 0 } elseif ($kind -ne 'test') { 1 } elseif ($_.build -eq $true) { 3 } else { 2 }
            "{0}`t{1}`t{2}" -f $stage, "$($_.holder)", "$($_.rule)"
        }
    })
    $buildStale = $false
    foreach ($entry in $ordered) {
        $isProof = $entry.isTestProof -eq $true
        $label = if ($isProof) { Get-ProofLabel $entry } else { "$($entry.rule) / $($entry.holder)" }
        $kind = if ($isProof) { 'proof' } else { $kindOf["$($entry.holder)"] }
        if (-not $isProof -and "$($entry.proof)" -ne 'run') {
            $skipped++
            Write-Host "$($entry.proof): $label ($($entry.why))"
            continue
        }

        $said = ''
        $ok = $false
        $saved = @{}
        try {
            if ($kind -eq 'guard') {
                $verdict = Invoke-GuardRow $entry
                $ok = $verdict.Proved
                $said = $verdict.Said
            } elseif ($kind -eq 'hook') {
                Set-Fault $entry $saved
                $result = Invoke-Hook $entry
                $ok = $result.Code -ne 0 -and $result.Output.Contains("$($entry.expect)")
                $said = if ($ok) { "refused, saying '$($entry.expect)'" } elseif ($result.Code -eq 0) { 'the hook let the call pass' } else { "the hook refused without saying '$($entry.expect)': $(($result.Output.Trim() -split "`n" | Select-Object -First 2) -join ' | ')" }
            } elseif ($kind -eq 'script') {
                $runKey = "$($entry.holder) $((Get-ScriptArguments $entry) -join ' ')"
                if (-not $baseline.ContainsKey($runKey)) {
                    $clean = Invoke-Script $entry
                    $baseline[$runKey] = if ($clean.Code -eq 0) { '' } else { "it fails without its fault (exit $($clean.Code)): $(($clean.Output.Trim() -split "`n" | Select-Object -First 2) -join ' | ')" }
                }
                if ($baseline[$runKey] -ne '') { $said = $baseline[$runKey] }
                else {
                    Set-Fault $entry $saved
                    Invoke-Git @('add', '-A')
                    $result = Invoke-Script $entry
                    $ok = $result.Code -ne 0 -and $result.Output.Contains("$($entry.expect)")
                    $said = if ($ok) { "failed, saying '$($entry.expect)'" } elseif ($result.Code -eq 0) { 'it passed with the fault planted' } else { "it failed without saying '$($entry.expect)': $(($result.Output.Trim() -split "`n" | Where-Object { $_.Trim() } | Select-Object -First 3) -join ' | ')" }
                }
            } elseif ($kind -eq 'test') {
                $test = Get-TestHolder "$($entry.holder)"
                # A fault in code is built with the fault planted: a build of the code as it was first is needed only
                # for the clean run of a project not yet run.
                $buildsItself = $entry.build -eq $true -and $baseline.ContainsKey($test.Project)
                if (-not $buildsItself -and (-not $built.ContainsKey($test.Project) -or $buildStale)) {
                    if ($buildStale) { $built.Clear(); $buildStale = $false }
                    $broken = Build-TestProject $test.Project
                    if ($broken) { throw $broken }
                }
                if (-not $baseline.ContainsKey($test.Project)) {
                    $classes = @($chosen | Where-Object { "$($_.proof)" -eq 'run' -and $kindOf["$($_.holder)"] -eq 'test' -and "$($_.holder)".StartsWith($test.Project + '/') } | ForEach-Object { (Get-TestHolder "$($_.holder)").Class } | Select-Object -Unique)
                    $baseline[$test.Project] = Invoke-TestClasses $test.Project $classes
                }
                $clean = $baseline[$test.Project]
                if (Test-Expected $clean.Failed $test.Class "$($entry.expect)") { $said = "$($entry.expect) fails without its fault" }
                elseif ($clean.Ran -eq 0) { $said = "no test of $($test.Project) ran in the copy (exit $($clean.Code)): $(($clean.Lines | Where-Object { $_.Trim() } | Select-Object -First 2) -join ' | ')" }
                else {
                    Set-Fault $entry $saved
                    Invoke-Git @('add', '-A')
                    if ($entry.build -eq $true) {
                        $buildStale = $true
                        $broken = Build-TestProject $test.Project
                        if ($broken) { throw $broken }
                    }
                    $result = Invoke-TestClasses $test.Project @($test.Class)
                    $ok = Test-Expected $result.Failed $test.Class "$($entry.expect)"
                    $said = if ($ok) { "$($entry.expect) failed" } elseif ($result.Ran -eq 0) { "no test ran (exit $($result.Code))" } elseif ($result.Failed.Count -eq 0) { "every test of $($test.Class) passed with the fault planted" } else { "other tests failed: $((@($result.Failed) | Select-Object -First 3) -join ', ')" }
                }
            } elseif ($kind -eq 'proof') {
                # A test proof: its methods run alone, first in the copy as it is (all the proofs' methods of the
                # project in one run), then with the fault; every method it names must have passed, and must fail.
                $named = @(Get-ProofTests $entry)
                $projects = @($named | ForEach-Object { $_.Project } | Select-Object -Unique)
                if ($projects.Count -ne 1) { throw "its tests are in $($projects.Count) projects: one entry names the tests of one project" }
                $project = $projects[0]
                $cleanKey = "proofs:$project"
                $buildsItself = $entry.build -eq $true -and $baseline.ContainsKey($cleanKey)
                if (-not $buildsItself -and (-not $built.ContainsKey($project) -or $buildStale)) {
                    if ($buildStale) { $built.Clear(); $buildStale = $false }
                    $broken = Build-TestProject $project
                    if ($broken) { throw $broken }
                }
                if (-not $baseline.ContainsKey($cleanKey)) {
                    $all = @($proofEntries | ForEach-Object { @(Get-ProofTests $_) } | Where-Object { $_.Project -eq $project })
                    $baseline[$cleanKey] = Invoke-TestMethods $project $all
                }
                $clean = $baseline[$cleanKey]
                $absent = @($named | Where-Object { (Get-TestOutcome $clean $_) -eq 'absent' } | ForEach-Object { $_.Name })
                $failing = @($named | Where-Object { (Get-TestOutcome $clean $_) -eq 'failed' } | ForEach-Object { $_.Name })
                if ($absent.Count -gt 0) { $said = "$($absent -join ', ') did not run in the copy (exit $($clean.Code)): no such test, or its project did not run" }
                elseif ($failing.Count -gt 0) { $said = "$($failing -join ', ') fails without its fault" }
                else {
                    Set-Fault $entry $saved
                    Invoke-Git @('add', '-A')
                    if ($entry.build -eq $true) {
                        $buildStale = $true
                        $broken = Build-TestProject $project
                        if ($broken) { throw $broken }
                    }
                    $result = Invoke-TestMethods $project $named
                    $standing = @($named | Where-Object { (Get-TestOutcome $result $_) -ne 'failed' } | ForEach-Object { $_.Name })
                    $ok = $result.Ran -gt 0 -and $standing.Count -eq 0
                    $said = if ($ok) { "every test it names failed: $(@($named | ForEach-Object { $_.Name }) -join ', ')" } elseif ($result.Ran -eq 0) { "no test ran (exit $($result.Code))" } else { "passed with the fault planted: $($standing -join ', ')" }
                }
            } else {
                $said = "a holder of the kind '$kind' is not run by this script"
            }
        } catch {
            $ok = $false
            $said = "$($_.Exception.Message)"
        } finally {
            if ($saved.Count -gt 0) {
                Restore-Fault $saved
                try { Invoke-Git @('add', '-A') } catch { }
            }
        }
        if ($ok) { $proved++; Write-Host "proved: $label`: $said" }
        else { $notProved.Add($label); Write-Host "NOT PROVED: $label`: $said" }
    }
} finally {
    if ($slot -ge 0) { Remove-LockHolder $slotNames[$slot]; $slots[$slot].ReleaseMutex() }
    $slots | ForEach-Object { $_.Dispose() }
    & dotnet build-server shutdown 2>&1 | Out-Null
    if ($Copy) { Write-Host "The run folder: $runFolder" }
    else { Remove-Item -LiteralPath $runFolder -Recurse -Force -ErrorAction SilentlyContinue }
}

$minutes = [Math]::Round(((Get-Date) - $started).TotalMinutes, 1)
Write-Host "Planted faults: $($chosen.Count + $proofEntries.Count) entries, $proved proved, $($notProved.Count) not proved, $skipped not run (by hand or not yet); $minutes minutes."
if ($proofEntries.Count -gt 0) {
    $proofsNotProved = @($notProved | Where-Object { $_.StartsWith('test-proof ') }).Count
    Write-Host "Test proofs: $($proofEntries.Count) entries of $(Split-Path -Leaf $proofsPath), $($proofEntries.Count - $proofsNotProved) proved, $proofsNotProved not proved."
}
if ($null -ne $tryEntry -and $notProved.Count -eq 0) {
    # The entry as data, for the record: a builder hands it over in its report or a file, and the coordinator puts it
    # into docs\axKit\planted-faults.json (one entry for a rule and a holder).
    Write-Host "Tried and proved. The entry for docs\axKit\planted-faults.json, as it was tried: $($tryEntry | ConvertTo-Json -Depth 8 -Compress)"
}
if ($notProved.Count -gt 0) {
    Write-Host "Not proved: $($notProved -join '; '). A holder that does not fail on its fault holds nothing there: mend the holder, or mark the entry not yet with the reason."
    exit 1
}
exit 0
