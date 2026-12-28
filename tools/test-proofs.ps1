<#
.SYNOPSIS
Holds every test to its proof: each test method a work adds or changes is seen to fail on a fault planted in what it
holds (docs\axKit\test-proofs.json), and each test class a work extends pairs a case that holds with its counterexample.

.DESCRIPTION
The maintainer, 2026-12-26: "please get protections in place to ensure tests are real and include counter examples
since we need to avoid allowing tests that are put in just to get approval. we need to include this as a mandatory
step in the process". Until then only the holders of a rule had a planted fault (tools\planted-faults.ps1); an
ordinary test, asserting what the code happens to do or nothing at all, got through. It holds the rule "tests-real" of
docs\axKit\rules.json (docs/axKit/working-process.md section 9.2).

The table, docs\axKit\test-proofs.json, an entry a line, which builders add to and the bring settles entry by entry:
  "kind"   always "fixed": a fault that must cause the failure (the random class is -Random's below, and keeps no
           record);
  "test"   one test method, "<Project>.Tests/<Class>.<Method>", or "tests", several, when one fault breaks them all,
           each of which must fail; a method may have an entry for each behaviour it holds;
  "fault"  planted-faults.json's own form: a list of changes, each to one file from the repository's top, find and
           put (the first find replaced), append, write (a whole file) or remove; never a file under tests/, fixtures
           included: a fault lies in what the test holds, never in the test or what it reads;
  "build"  true when the fault is in code the test runs rather than reads, and the test project is built again;
           required of a fault in a .cs or a .csproj file (-Check and -Try refuse an entry without it, the line
           saying what to add: an entry passed with its fault planted on 2026-12-26, its project not built again);
  "why"    one sentence: what the fault breaks that the test claims.
A fault is the smallest change that breaks the behaviour the test claims to hold, never one that breaks the build or
deletes the code.

  -Check              every entry in form; every test named a [Fact] or [Theory] method of its class; no fault under
                      tests/; no entry written twice (the same tests and the same fault); and every find in its file,
                      held by tools\planted-faults.ps1 -Proofs -Check, the one reader of a fault. tools\planted-faults.ps1
                      -Check runs it, and so it is among the quick checks (tools\pages.ps1).
  -Changed [-Base <c>]  the test methods the work added or whose text changed: the C# methods marked [Fact] or
                      [Theory] in the files of tests/ that differ from the base (committed or not, and the untracked
                      ones), each method's text, from its first attribute to its closing brace, read from the file and
                      compared with the base's. One line each, "new: <test>: ..." or "changed: <test>: ...", with
                      whether an entry names it. Exit 1 when one has none. The base: the commit given, else the common
                      base with origin/main, else with main.
  -Counter [-Base <c>]  for each test class the work added or extended (a method new to it), whether its new methods
                      hold a counterexample: an assertion of the refusing side (Assert.False, DoesNotContain, NotEqual,
                      Null, Empty, Throws, ThrowsAny, DoesNotMatch, NotSame, an expected exit code other than 0, an
                      assertion that a thing is refused), or a line "// No counterexample: <why>" above the class. And
                      each method added or changed that asserts nothing, or whose assertions compare literals alone
                      (Assert.True(true), Assert.Equal(1, 1)), is refused. Exit 1 when one is refused. -Changed and
                      -Counter may be given together.
  -Try <file>         the entries of the file (one entry, or {"entries": [...]}) held to their form as -Check holds
                      them, then planted in a copy of the repository and their tests run, through
                      tools\planted-faults.ps1 -Proofs: an entry passes only when every test it names passed without
                      the fault and fails with it.
  -TryNew [-Base <c>]  the entries a work is to try, chosen here and tried as -Try tries a file: each entry of the
                      table that the base does not hold word for word (added, or changed), and each entry that names a
                      test method -Changed names (Get-WorkMethods, its one reader); the base as -Changed takes it. One
                      line each entry chosen, "try: <tests>: added or changed" or "try: <tests>: names a test the work
                      added or changed"; nothing chosen, exit 0. Exit 2 when the base is no commit, or the table is
                      there and does not read. It is the one place that chooses them: tools\hand-back.ps1 runs it with
                      its unit's base, and the development server's try_proofs with no argument, so that a contributor
                      sees its new test fail on its fault before the hand-back.
  -Inventory          the test classes that no entry names at all, by project, with their test methods' counts: the
                      leaf units of later work, never a gate on old code. Exit 0.
  -Random <test> [-Count <n>]  the placeholder of the random class (the maintainer's direction of 2026-12-26: fixed
                      mutations now, random high-variance ones around a test later, against test hacking and overfit
                      tests): n changes (5 when none is given) of a small closed set, a comparison turned, a number or
                      a string changed, a statement line removed, each planted alone in the files the test's fixed
                      entries name, the test run on each (tools\planted-faults.ps1 -Proofs), and the changes it did
                      not catch printed. It gates nothing and writes no record; a better tool takes its place later.
  -Against <file>     faults tried against test classes, not one test method (the entry point of tools\mutants.ps1,
                      u66): the file holds {"classes": ["<Project>.Tests/<Class>", ...], "faults": [{"id": "...",
                      "fault": [{"file", "find", "put"}]}]}, and "runner" (a script of the repository, run in the
                      copy in place of dotnet test: its exit code not 0 is a test failing; for this script's own
                      tests). The repository is copied once, the classes run on it as it is (they must pass), then each
                      fault is planted alone, the classes run, and the fault taken out. One line each, "killed: <id>:
                      <what failed>", "survived: <id>: every test passed" or "not tried: <id>: <why>", then the count.
                      A fault under tests/ or with a find its file lacks is refused before anything is copied (exit 1);
                      exit 2 when the file does not read; exit 1 when the classes fail without a fault or a fault was
                      not tried; else 0, a survivor being a finding and no failure.
  -Record <file>      another table, for this script's tests (TestProofsScriptTests).

The script stays ASCII.

.EXAMPLE
  .\tools\test-proofs.ps1 -Changed -Counter            the work's test methods: each with its proof, each class with its counterexample
  .\tools\test-proofs.ps1 -Check                       the table in form, every test and every find there
  .\tools\test-proofs.ps1 -Try $env:TEMP\axkit-work\proofs.json   a work's entries planted and run
  .\tools\test-proofs.ps1 -TryNew                      the entries this work added or changed, and those of its tests, planted and run
  .\tools\test-proofs.ps1 -Inventory                   the classes without any proof
  .\tools\test-proofs.ps1 -Random AxKit.Tests/PlantedFaultsScriptTests.Try_plants_one_fault_from_a_file_gives_the_entry_back_when_proved_and_leaves_the_record_alone -Count 3

.ROLE
  Group: check
  For: builder, coordinator, scripts
  Example: .\tools\test-proofs.ps1 -Changed -Counter
#>
[CmdletBinding()]
param([switch]$Check, [switch]$Changed, [switch]$Counter, [string]$Try = '', [switch]$TryNew, [switch]$Inventory, [string]$Base = '', [string]$Random = '', [int]$Count = 5, [string]$Record = '', [string]$Against = '')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $root 'tools\ordinal.ps1')
. (Join-Path $root 'tools\hand-back-record.ps1')

$recordPath = if ($Record -ne '') { [IO.Path]::GetFullPath($Record) } else { Join-Path $root 'docs\axKit\test-proofs.json' }
$recordLeaf = Split-Path -Leaf $recordPath
$powershell = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'

$modes = @(@($Check.IsPresent, ($Changed.IsPresent -or $Counter.IsPresent), ($Try -ne ''), $TryNew.IsPresent, $Inventory.IsPresent, ($Random -ne ''), ($Against -ne '')) | Where-Object { $_ }).Count
if ($modes -ne 1) {
    Write-Host 'Give one of -Check, -Changed and -Counter (together or alone), -Try <file>, -TryNew, -Inventory, -Random <test>, -Against <file>.'
    exit 2
}

# ---- reading C# ----
$declarationPattern = New-Object regex '^\s*(?:(?:public|internal|private|protected|sealed|static|partial|abstract|file|readonly)\s+)*(?:class|record|struct)\s+(\w+)'
$signaturePattern = New-Object regex '^(\s*)(?:(?:public|internal|private|protected|static|async|override|virtual)\s+)*(?:void|Task|ValueTask)\s+(\w+)\s*\('
$testAttributePattern = New-Object regex '^\[\s*(?:Xunit\.)?(?:Fact|Theory)\b'
# An attribute's line starts with its name (after a target such as assembly:); a line of a dictionary's initializer
# (["class"] = ...) or a collection ([0], [ alone) starts with no name and is code, never an attribute.
$attributeLinePattern = New-Object regex '^\[\s*(?:\w+\s*:\s*)?[A-Za-z_][\w.]*\s*(?:\(|\]|,|$)'
$assertPattern = New-Object regex '\bAssert\.(\w+)\s*(?:<[^>()]*>)?\s*\('
$helperPattern = New-Object regex '(?<![\w.])(Assert\w+)\s*\('
$refusingPattern = New-Object regex '\bAssert\.(?:False|DoesNotContain|NotEqual|Null|Empty|Throws|ThrowsAny|ThrowsAsync|ThrowsAnyAsync|DoesNotMatch|NotSame|NotStrictEqual)\b'
$refusingExitPattern = New-Object regex '(?:Assert\.Equal\(\s*[1-9]\d*\s*,[^;\r\n]*ExitCode|ExitCode\s*==\s*[1-9]|ExitCode\s*!=\s*0)'
$refusedWordPattern = New-Object regex 'refus', ([Text.RegularExpressions.RegexOptions]::IgnoreCase)
$literalPattern = New-Object regex '^(?:true|false|null|default|-?\d[\d_]*(?:\.\d+)?[fFdDmMlLuU]?|"(?:[^"\\]|\\.)*"|@"(?:[^"]|"")*"|''(?:[^''\\]|\\.)'')$'
$noCounterPattern = New-Object regex '^\s*//\s*No counterexample:\s*\S'

# The test methods of a C# text: each method marked [Fact] or [Theory], with its class (the innermost class whose
# closing brace, at its declaration's indent, is not yet passed), its name, its text (from its first attribute line to
# the closing brace at the signature's indent, line ends as LF and trailing spaces aside) and its code (the same from
# the signature on, attributes aside).
function Get-TestMethods([string]$Text) {
    $found = New-Object System.Collections.Generic.List[object]
    if (-not $Text) { return @() }
    $lines = $Text.Replace("`r`n", "`n").Split([char]10)
    $open = New-Object System.Collections.Generic.List[object]
    $attributeStart = -1
    $isTest = $false
    $inAttribute = $false
    $inRaw = $false
    for ($at = 0; $at -lt $lines.Count; $at++) {
        $line = $lines[$at]
        $trimmed = $line.Trim()
        # A raw string over several lines (a stand-in class of a test, a fixture) is text, never code: its lines are
        # passed over, from the line that opens it to the line that closes it.
        $quotes = ($line.Length - $line.Replace('"""', '').Length) / 3
        if ($inRaw) {
            if ($quotes % 2 -eq 1) { $inRaw = $false }
            continue
        }
        if ($quotes % 2 -eq 1) { $inRaw = $true; continue }
        if ($inAttribute) {
            if ($trimmed.EndsWith(']')) { $inAttribute = $false }
            continue
        }
        if ($open.Count -gt 0 -and $line.TrimEnd() -eq ($open[$open.Count - 1].Indent + '}')) { $open.RemoveAt($open.Count - 1); continue }
        $declared = $declarationPattern.Match($line)
        if ($declared.Success) {
            # A declaration that ends without a body (a record of parameters alone, on one line or several, ended by
            # its semicolon) or with an empty one on its line holds nothing: it is passed over to its last line.
            $last = $at
            while ($last + 1 -lt $lines.Count -and -not ($lines[$last].Contains('{') -or $lines[$last].TrimEnd().EndsWith(';'))) { $last++ }
            $tail = $lines[$last].Trim()
            if ($trimmed.Contains('}') -or ($tail.EndsWith(';') -and -not $tail.Contains('{'))) { $at = $last }
            else {
                $open.Add([pscustomobject]@{ Name = $declared.Groups[1].Value; Indent = $line.Substring(0, $line.Length - $line.TrimStart().Length) })
            }
            $attributeStart = -1
            $isTest = $false
            continue
        }
        $class = if ($open.Count -gt 0) { $open[$open.Count - 1].Name } else { '' }
        if ($attributeLinePattern.IsMatch($trimmed)) {
            if ($attributeStart -lt 0) { $attributeStart = $at }
            if ($testAttributePattern.IsMatch($trimmed)) { $isTest = $true }
            if (-not $trimmed.EndsWith(']')) { $inAttribute = $true }
            continue
        }
        if ($trimmed -eq '' -or $trimmed.StartsWith('//')) { continue }
        $signature = $signaturePattern.Match($line)
        if ($isTest -and $signature.Success) {
            $indent = $signature.Groups[1].Value
            $end = -1
            $arrow = $line.Contains('=>') -or ($at + 1 -lt $lines.Count -and $lines[$at + 1].Trim().StartsWith('=>'))
            for ($next = $at; $next -lt $lines.Count; $next++) {
                if ($arrow) { if ($lines[$next].TrimEnd().EndsWith(';')) { $end = $next; break } }
                elseif ($next -gt $at -and $lines[$next].TrimEnd() -eq ($indent + '}')) { $end = $next; break }
            }
            if ($end -ge 0) {
                $from = if ($attributeStart -ge 0) { $attributeStart } else { $at }
                $whole = @($lines[$from..$end] | ForEach-Object { $_.TrimEnd() }) -join "`n"
                $code = @($lines[$at..$end] | ForEach-Object { $_.TrimEnd() }) -join "`n"
                $found.Add([pscustomobject]@{ Class = $class; Method = $signature.Groups[2].Value; Text = $whole; Code = $code })
                $at = $end
            }
        }
        $attributeStart = -1
        $isTest = $false
    }
    return $found.ToArray()
}

# What a call's parentheses hold, from the character after its opening parenthesis, on the same line; $null when the
# call goes on past the line or holds a raw string.
function Get-CallArguments([string]$Line, [int]$Start) {
    $depth = 1
    $at = $Start
    while ($at -lt $Line.Length) {
        $c = $Line[$at]
        if ($c -eq '"') {
            if ($at + 2 -lt $Line.Length -and $Line[$at + 1] -eq '"' -and $Line[$at + 2] -eq '"') { return $null }
            $verbatim = $at -gt 0 -and ($Line[$at - 1] -eq '@' -or ($at -gt 1 -and $Line[$at - 1] -eq '$' -and $Line[$at - 2] -eq '@'))
            $at++
            while ($at -lt $Line.Length) {
                if ($verbatim -and $Line[$at] -eq '"' -and $at + 1 -lt $Line.Length -and $Line[$at + 1] -eq '"') { $at += 2; continue }
                if (-not $verbatim -and $Line[$at] -eq '\') { $at += 2; continue }
                if ($Line[$at] -eq '"') { break }
                $at++
            }
            $at++
            continue
        }
        if ($c -eq "'") {
            $step = 2
            if ($at + 1 -lt $Line.Length -and $Line[$at + 1] -eq '\') { $step = 3 }
            $at += $step
            while ($at -lt $Line.Length -and $Line[$at] -ne "'") { $at++ }
            $at++
            continue
        }
        if ($c -eq '(') { $depth++ }
        elseif ($c -eq ')') {
            $depth--
            if ($depth -eq 0) { return $Line.Substring($Start, $at - $Start) }
        }
        $at++
    }
    return $null
}

# A call's arguments split at the commas outside brackets and strings.
function Split-Arguments([string]$Text) {
    $parts = New-Object System.Collections.Generic.List[string]
    $depth = 0
    $from = 0
    $at = 0
    while ($at -lt $Text.Length) {
        $c = $Text[$at]
        if ($c -eq '"') {
            $verbatim = $at -gt 0 -and $Text[$at - 1] -eq '@'
            $at++
            while ($at -lt $Text.Length) {
                if ($verbatim -and $Text[$at] -eq '"' -and $at + 1 -lt $Text.Length -and $Text[$at + 1] -eq '"') { $at += 2; continue }
                if (-not $verbatim -and $Text[$at] -eq '\') { $at += 2; continue }
                if ($Text[$at] -eq '"') { break }
                $at++
            }
        } elseif ('([{'.Contains([string]$c)) { $depth++ }
        elseif (')]}'.Contains([string]$c)) { $depth-- }
        elseif ($c -eq ',' -and $depth -eq 0) { $parts.Add($Text.Substring($from, $at - $from).Trim()); $from = $at + 1 }
        $at++
    }
    $parts.Add($Text.Substring($from).Trim())
    return $parts.ToArray()
}

# The assertions of a method's code: each with its name, whether it is a helper of the test's own (AssertSpoken(...)),
# and whether it compares literals alone.
function Get-Assertions([string]$Code) {
    $found = New-Object System.Collections.Generic.List[object]
    foreach ($line in $Code.Split([char]10)) {
        if ($line.Trim().StartsWith('//')) { continue }
        foreach ($match in $assertPattern.Matches($line)) {
            $arguments = Get-CallArguments $line ($match.Index + $match.Length)
            $literal = $false
            if ($null -ne $arguments -and $arguments.Trim()) {
                $literal = @(Split-Arguments $arguments | Where-Object { -not $literalPattern.IsMatch($_) }).Count -eq 0
            }
            $found.Add([pscustomobject]@{ Name = $match.Groups[1].Value; Helper = $false; Literal = $literal; Line = $line })
        }
        foreach ($match in $helperPattern.Matches($line)) {
            $found.Add([pscustomobject]@{ Name = $match.Groups[1].Value; Helper = $true; Literal = $false; Line = $line })
        }
    }
    return $found.ToArray()
}

# Whether a method's code asserts the refusing side: a refusing assertion, an expected exit code other than 0, or an
# assertion that a thing is refused.
function Test-Refusing($Method) {
    if ($refusingPattern.IsMatch($Method.Code) -or $refusingExitPattern.IsMatch($Method.Code)) { return $true }
    foreach ($assertion in @(Get-Assertions $Method.Code)) {
        if ($refusedWordPattern.IsMatch($assertion.Line)) { return $true }
    }
    return $false
}

# The reason a class gives for having no counterexample, "// No counterexample: <why>" in the block of comments and
# attributes right above its declaration; '' when it gives none.
function Get-NoCounterReason([string]$Text, [string]$Class) {
    if (-not $Text) { return '' }
    $lines = $Text.Replace("`r`n", "`n").Split([char]10)
    for ($at = 0; $at -lt $lines.Count; $at++) {
        $declared = $declarationPattern.Match($lines[$at])
        if (-not $declared.Success -or $declared.Groups[1].Value -ne $Class) { continue }
        for ($up = $at - 1; $up -ge 0; $up--) {
            $trimmed = $lines[$up].Trim()
            if (-not ($trimmed.StartsWith('//') -or $trimmed.StartsWith('['))) { break }
            if ($noCounterPattern.IsMatch($lines[$up])) { return $trimmed.Substring($trimmed.IndexOf(':') + 1).Trim() }
        }
    }
    return ''
}

# ---- the table ----
function Read-Proofs([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return [pscustomobject]@{ There = $false; About = ''; Entries = @(); Why = "there is no $Path" } }
    try { $document = [IO.File]::ReadAllText($Path, [Text.Encoding]::UTF8) | ConvertFrom-Json }
    catch { return [pscustomobject]@{ There = $false; About = ''; Entries = @(); Why = "$Path does not read as JSON: $($_.Exception.Message)" } }
    if ($null -ne $document.PSObject.Properties['entries']) {
        return [pscustomobject]@{ There = $true; About = "$($document.about)"; Entries = @(@($document.entries) | Where-Object { $null -ne $_ }); Why = '' }
    }
    return [pscustomobject]@{ There = $true; About = ''; Entries = @($document); Why = '' }
}

# The tests an entry names: its test, or its tests.
function Get-EntryTests($Entry) {
    $names = @()
    if ($null -ne $Entry.PSObject.Properties['test']) { $names += @($Entry.test) }
    if ($null -ne $Entry.PSObject.Properties['tests']) { $names += @($Entry.tests) }
    return @($names | ForEach-Object { "$_".Trim() } | Where-Object { $_ })
}

function Get-EntryLabel($Entry, [int]$Number) {
    return "entry $Number ($((Get-EntryTests $Entry) -join ', '))"
}

# The test methods of a class in a test project, read from the project's files that declare the class.
$projectFiles = @{}
$classMethods = @{}
function Get-ClassMethods([string]$Project, [string]$Class) {
    $key = "$Project/$Class"
    if ($classMethods.ContainsKey($key)) { return $classMethods[$key] }
    if (-not $projectFiles.ContainsKey($Project)) {
        $folder = Join-Path $root "tests\$Project"
        $files = @()
        if (Test-Path -LiteralPath $folder -PathType Container) {
            $files = @(Get-ChildItem -LiteralPath $folder -Recurse -File -Filter '*.cs' | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } | ForEach-Object { $_.FullName })
        }
        $projectFiles[$Project] = $files
    }
    $names = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    $declared = New-Object regex ('\b(?:class|record|struct)\s+' + [regex]::Escape($Class) + '\b')
    foreach ($file in @($projectFiles[$Project])) {
        $text = [IO.File]::ReadAllText($file)
        if (-not $declared.IsMatch($text)) { continue }
        foreach ($method in @(Get-TestMethods $text)) { if ($method.Class -eq $Class) { [void]$names.Add($method.Method) } }
    }
    $classMethods[$key] = $names
    return $names
}

$namePattern = New-Object regex '^([A-Za-z0-9_.]+)/(\w+)\.(\w+)$'

# What is wrong with one entry's form, its tests and its faults' files (the finds are held by planted-faults.ps1).
function Get-EntryProblems($Entry, [string]$Label) {
    $said = New-Object System.Collections.Generic.List[string]
    if ("$($Entry.kind)" -ne 'fixed') { $said.Add("$Label has the kind '$($Entry.kind)': every entry of the table is fixed, a fault that must cause the failure (the random class is -Random's, and keeps no record).") }
    $hasOne = $null -ne $Entry.PSObject.Properties['test']
    $hasSeveral = $null -ne $Entry.PSObject.Properties['tests']
    if ($hasOne -eq $hasSeveral) { $said.Add("$Label names its tests in $(if ($hasOne) { 'both test and tests' } else { 'neither test nor tests' }): one test in test, several in tests.") }
    $names = @(Get-EntryTests $Entry)
    if ($names.Count -eq 0) { $said.Add("$Label names no test.") }
    $projects = @{}
    foreach ($name in $names) {
        $parts = $namePattern.Match($name)
        if (-not $parts.Success) { $said.Add("$Label names '$name', which is not <Project>.Tests/<Class>.<Method>."); continue }
        $projects[$parts.Groups[1].Value] = $true
        $methods = Get-ClassMethods $parts.Groups[1].Value $parts.Groups[2].Value
        if (-not $methods.Contains($parts.Groups[3].Value)) { $said.Add("$Label names $name, which is no [Fact] or [Theory] method of $($parts.Groups[2].Value) in tests\$($parts.Groups[1].Value).") }
    }
    if ($projects.Count -gt 1) { $said.Add("$Label names tests of $($projects.Count) projects: one entry names the tests of one project.") }
    if (-not "$($Entry.why)".Trim()) { $said.Add("$Label says no why: one sentence, what the fault breaks that the test claims.") }
    if ($null -ne $Entry.PSObject.Properties['build'] -and -not ($Entry.build -is [bool])) { $said.Add("$Label has the build '$($Entry.build)': true or false.") }
    $changes = @()
    if ($null -ne $Entry.PSObject.Properties['fault']) { $changes = @(@($Entry.fault) | Where-Object { $null -ne $_ }) }
    if ($changes.Count -eq 0) { $said.Add("$Label has no fault.") }
    foreach ($change in $changes) {
        $file = "$($change.file)".Replace('\', '/')
        if (-not $file.Trim() -or $file.Contains('..') -or [IO.Path]::IsPathRooted($file)) { $said.Add("$Label changes the file '$file': a path from the repository's top, without '..'."); continue }
        if ($file.TrimStart('.', '/').StartsWith('tests/', [StringComparison]::OrdinalIgnoreCase)) { $said.Add("$Label plants its fault in $file, under tests/: a fault lies in what the test holds, never in the test or the fixtures it reads.") }
        $ways = @(@('find', 'append', 'write', 'remove') | Where-Object { $null -ne $change.PSObject.Properties[$_] })
        if ($ways.Count -ne 1) { $said.Add("$Label changes $file in $($ways.Count) ways: one of find (with put), append, write and remove.") }
        if ($ways -contains 'find' -and ($null -eq $change.PSObject.Properties['put'] -or -not "$($change.find)")) { $said.Add("$Label finds an empty text or puts nothing in $file.") }
    }
    # A fault in code is built: without "build": true the test project is not built again, and the test runs the code as
    # it was (an entry passed with its fault planted so on 2026-12-26). A fault under tests/ is refused above already.
    $code = @($changes | ForEach-Object { "$($_.file)".Replace('\', '/') } | Where-Object { $_ -match '\.(cs|csproj)$' -and -not $_.TrimStart('.', '/').StartsWith('tests/', [StringComparison]::OrdinalIgnoreCase) } | Select-Object -Unique)
    if ($code.Count -gt 0 -and $Entry.build -ne $true) { $said.Add("$Label plants its fault in code ($($code -join ', ')) without ""build"": true: add ""build"": true to the entry, so that the test project is built again with the fault in it.") }
    return $said.ToArray()
}

# An entry's key: its tests and its fault, so that one test may have an entry for each behaviour it holds.
function Get-EntryKey($Entry) {
    $fault = if ($null -ne $Entry.PSObject.Properties['fault']) { ConvertTo-Json -InputObject @($Entry.fault) -Depth 8 -Compress } else { '' }
    return ((@(Sort-Ordinal @(Get-EntryTests $Entry)) -join ', ') + "`t" + $fault)
}

# A Windows PowerShell run of a script of the repository, to its end: its exit code and every line it wrote.
function Invoke-Script([string]$Script, [string[]]$Arguments, [switch]$Echo) {
    $ErrorActionPreference = 'Continue'
    $lines = New-Object System.Collections.Generic.List[string]
    & $powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root $Script) @Arguments 2>&1 | ForEach-Object {
        $text = "$_"
        $lines.Add($text)
        if ($Echo) { Write-Host $text }
    }
    return [pscustomobject]@{ Code = $LASTEXITCODE; Lines = $lines.ToArray() }
}

function Get-GitLines([string[]]$Arguments) {
    $ErrorActionPreference = 'Continue'
    return @(& git -C $root -c core.quotepath=false @Arguments 2>$null | ForEach-Object { ([string]$_).Trim() } | Where-Object { $_ })
}

# ---- -Check ----
if ($Check) {
    $table = Read-Proofs $recordPath
    if (-not $table.There) { Write-Host "$recordLeaf does not hold: $($table.Why)."; exit 1 }
    $problems = New-Object System.Collections.Generic.List[string]
    if ($Record -eq '' -and -not $table.About.Trim()) { $problems.Add("$recordLeaf has no about.") }
    $seen = @{}
    $number = 0
    $named = 0
    foreach ($entry in @($table.Entries)) {
        $number++
        $label = Get-EntryLabel $entry $number
        foreach ($one in @(Get-EntryProblems $entry $label)) { $problems.Add($one) }
        $key = Get-EntryKey $entry
        if ($seen.ContainsKey($key)) { $problems.Add("$label is written twice: entry $($seen[$key]) names the same tests with the same fault.") }
        else { $seen[$key] = $number }
        $named += @(Get-EntryTests $entry).Count
    }
    # Every find in its file: held by tools\planted-faults.ps1, the one reader of a fault.
    $finds = Invoke-Script 'tools\planted-faults.ps1' @('-Proofs', $recordPath, '-Check')
    if ($finds.Code -ne 0) { foreach ($line in @($finds.Lines | Where-Object { "$_".Trim() })) { $problems.Add($line) } }
    if ($problems.Count -gt 0) {
        $problems | ForEach-Object { Write-Host $_ }
        Write-Host "$recordLeaf does not hold: $($problems.Count) thing(s) to correct."
        exit 1
    }
    Write-Host "$recordLeaf holds: $($table.Entries.Count) entries, $named test methods named, every fault outside tests/ and every find in its file."
    exit 0
}

# ---- -Changed and -Counter ----
function Get-WorkBase {
    if ($Base.Trim()) { return $Base.Trim() }
    foreach ($other in 'origin/main', 'main') {
        $found = @(Get-GitLines @('merge-base', 'HEAD', $other) | Select-Object -First 1)
        if ($found.Count -gt 0) { return $found[0] }
    }
    return 'HEAD'
}

# The test methods the work added or whose text changed since the base: Key, Project, Class, Method, State (new or
# changed), Text, Code and FileText (the file as it is now).
function Get-WorkMethods([string]$WorkBase) {
    $paths = @(Sort-Ordinal @(@(Get-GitLines @('diff', '--name-only', '--no-renames', $WorkBase, '--', 'tests')) + @(Get-GitLines @('ls-files', '--others', '--exclude-standard', '--', 'tests')) | Select-Object -Unique))
    $paths = @($paths | Where-Object { $_ -match '^tests/[^/]+/.+\.cs$' -and $_ -notmatch '/(bin|obj)/' })
    $now = [ordered]@{}
    $was = @{}
    $utf8 = New-Object Text.UTF8Encoding($false)
    foreach ($path in $paths) {
        $project = $path.Split('/')[1]
        $full = Join-Path $root ($path -replace '/', '\')
        $nowText = if (Test-Path -LiteralPath $full -PathType Leaf) { [IO.File]::ReadAllText($full) } else { '' }
        $bytes = Get-GitOutputBytes $root @('show', "${WorkBase}:$path")
        $baseText = if ($null -eq $bytes) { '' } else { $utf8.GetString($bytes) }
        foreach ($method in @(Get-TestMethods $nowText)) {
            $key = "$project/$($method.Class).$($method.Method)"
            $now[$key] = [pscustomobject]@{ Key = $key; Project = $project; Class = $method.Class; Method = $method.Method; State = ''; Text = $method.Text; Code = $method.Code; FileText = $nowText }
        }
        foreach ($method in @(Get-TestMethods $baseText)) { $was["$project/$($method.Class).$($method.Method)"] = $method.Text }
    }
    $found = New-Object System.Collections.Generic.List[object]
    foreach ($key in $now.Keys) {
        $method = $now[$key]
        if (-not $was.ContainsKey($key)) { $method.State = 'new' }
        elseif ($was[$key] -cne $method.Text) { $method.State = 'changed' }
        else { continue }
        $found.Add($method)
    }
    return $found.ToArray()
}

if ($Changed -or $Counter) {
    $workBase = Get-WorkBase
    $short = if ($workBase.Length -gt 8) { $workBase.Substring(0, 8) } else { $workBase }
    $methods = @(Get-WorkMethods $workBase)
    $failed = $false
    if ($Changed) {
        $table = Read-Proofs $recordPath
        $names = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
        foreach ($entry in @($table.Entries)) { foreach ($name in @(Get-EntryTests $entry)) { [void]$names.Add($name) } }
        $without = 0
        foreach ($method in $methods) {
            if ($names.Contains($method.Key)) { Write-Host "$($method.State): $($method.Key): an entry of $recordLeaf names it." }
            else { $without++; Write-Host "$($method.State): $($method.Key): no entry of $recordLeaf names it." }
        }
        if ($without -gt 0) {
            Write-Host "Write each one's proof in docs\axKit\test-proofs.json: the fault planted outside tests/ that makes it fail, and why (docs/axKit/working-process.md section 9.2)."
            $failed = $true
        }
        Write-Host "test-proofs: $($methods.Count) test method(s) added or changed since $short, $without without an entry in $recordLeaf."
    }
    if ($Counter) {
        $refusedClasses = 0
        $refusedMethods = 0
        $classes = @{}
        $classOrder = New-Object System.Collections.Generic.List[string]
        foreach ($method in $methods) {
            $assertions = @(Get-Assertions $method.Code)
            if ($assertions.Count -eq 0) { $refusedMethods++; Write-Host "refused: $($method.Key) asserts nothing: a test holds a behaviour by asserting it." }
            elseif (@($assertions | Where-Object { -not $_.Literal }).Count -eq 0) { $refusedMethods++; Write-Host "refused: $($method.Key) compares literals alone: assert what the code gives, not a value against itself." }
            if ($method.State -ne 'new') { continue }
            $classKey = "$($method.Project)/$($method.Class)"
            if (-not $classes.ContainsKey($classKey)) { $classes[$classKey] = New-Object System.Collections.Generic.List[object]; $classOrder.Add($classKey) }
            $classes[$classKey].Add($method)
        }
        foreach ($classKey in $classOrder) {
            $added = @($classes[$classKey].ToArray())
            $holding = @($added | Where-Object { Test-Refusing $_ } | ForEach-Object { $_.Method })
            $reason = ''
            foreach ($method in $added) { if (-not $reason) { $reason = Get-NoCounterReason $method.FileText $method.Class } }
            if ($holding.Count -gt 0) { Write-Host "ok: class ${classKey}: its new cases hold a counterexample ($($holding -join ', '))." }
            elseif ($reason) { Write-Host "ok: class ${classKey}: no counterexample, and it says why: $reason" }
            else {
                $refusedClasses++
                Write-Host "refused: class ${classKey}: none of its $($added.Count) new case(s) holds a counterexample: add a case that must be refused, must not happen or gives the other answer, or write '// No counterexample: <why>' above the class."
            }
        }
        if ($refusedClasses + $refusedMethods -gt 0) { $failed = $true }
        Write-Host "test-proofs: $($classes.Count) class(es) added or extended since $short, $refusedClasses without a counterexample; $($methods.Count) method(s) read, $refusedMethods asserting nothing or literals alone."
    }
    if ($failed) { exit 1 }
    exit 0
}

# ---- -Try and -TryNew ----
# The entries of a file held to their form as -Check holds them, then planted in a copy and their tests run through
# tools\planted-faults.ps1 -Proofs; the exit code: 0 proved, 1 not proved or not in form, 2 not read. $Shown names the
# file in what it says.
function Invoke-ProofTry([string]$TryPath, [string]$Shown) {
    $given = Read-Proofs $TryPath
    if (-not $given.There) { Write-Host "Not tried: $($given.Why)."; return 2 }
    $tryProblems = New-Object System.Collections.Generic.List[string]
    if ($given.Entries.Count -eq 0) { $tryProblems.Add("$Shown holds no entry.") }
    $seen = @{}
    $number = 0
    foreach ($entry in @($given.Entries)) {
        $number++
        $label = Get-EntryLabel $entry $number
        foreach ($one in @(Get-EntryProblems $entry $label)) { $tryProblems.Add($one) }
        $key = Get-EntryKey $entry
        if ($seen.ContainsKey($key)) { $tryProblems.Add("$label is written twice: entry $($seen[$key]) names the same tests with the same fault.") }
        else { $seen[$key] = $number }
    }
    if ($tryProblems.Count -gt 0) {
        $tryProblems | ForEach-Object { Write-Host $_ }
        Write-Host "test-proofs: not tried, $($tryProblems.Count) thing(s) to correct in the entries of $Shown."
        return 1
    }
    $run = Invoke-Script 'tools\planted-faults.ps1' @('-Proofs', $TryPath) -Echo
    if ($run.Code -eq 0) { Write-Host "test-proofs: tried and proved, $($given.Entries.Count) entries: every test each names passed without its fault and failed with it."; return 0 }
    Write-Host "test-proofs: not proved (exit $($run.Code)): a test that does not fail on its fault holds nothing there; mend the test, or the fault, never weakened to suit it."
    return 1
}

if ($Try -ne '') {
    if (-not (Test-Path -LiteralPath $Try -PathType Leaf)) { Write-Host "No file $Try with the entries to try."; exit 2 }
    exit (Invoke-ProofTry ([IO.Path]::GetFullPath($Try)) $Try)
}

# The entries of the table a work is to try (the set tools\hand-back.ps1 tries): each entry the base's table does not
# hold word for word, as JSON, and each entry that names a test method the work added or changed. Each comes back with
# Entry and Why, "added or changed" or "names a test the work added or changed".
function Get-NewProofs([string]$WorkBase) {
    $chosen = New-Object System.Collections.Generic.List[object]
    $now = Read-Proofs $recordPath
    if (-not $now.There) { return $chosen.ToArray() }
    $relative = ''
    if ($recordPath.StartsWith($root + '\', [StringComparison]::OrdinalIgnoreCase)) { $relative = $recordPath.Substring($root.Length + 1).Replace('\', '/') }
    $was = @{}
    if ($relative) {
        $bytes = Get-GitOutputBytes $root @('show', "${WorkBase}:$relative")
        if ($null -ne $bytes) {
            try {
                $document = (New-Object Text.UTF8Encoding($false)).GetString($bytes) | ConvertFrom-Json -ErrorAction Stop
                foreach ($entry in @(@($document.entries) | Where-Object { $null -ne $_ })) { $was[(ConvertTo-Json -InputObject $entry -Depth 10 -Compress)] = $true }
            } catch { $was = @{} }
        }
    }
    $workTests = @(Get-WorkMethods $WorkBase | ForEach-Object { $_.Key })
    foreach ($entry in @($now.Entries)) {
        $isNew = -not $was.ContainsKey((ConvertTo-Json -InputObject $entry -Depth 10 -Compress))
        $namesWork = @(Get-EntryTests $entry | Where-Object { $workTests -contains $_ }).Count -gt 0
        if ($isNew) { $chosen.Add([pscustomobject]@{ Entry = $entry; Why = 'added or changed' }) }
        elseif ($namesWork) { $chosen.Add([pscustomobject]@{ Entry = $entry; Why = 'names a test the work added or changed' }) }
    }
    return $chosen.ToArray()
}

if ($TryNew) {
    $workBase = Get-WorkBase
    $short = if ($workBase.Length -gt 8) { $workBase.Substring(0, 8) } else { $workBase }
    # A base that is no commit would count every entry as new: refused, as tools\hand-back.ps1 holds its own base.
    $ErrorActionPreference = 'Continue'
    & git -C $root cat-file -e "$workBase^{commit}" 2>$null
    $baseFound = $LASTEXITCODE -eq 0
    $ErrorActionPreference = 'Stop'
    if (-not $baseFound) { Write-Host "test-proofs: not tried: the base $workBase is no commit of this repository."; exit 2 }
    $table = Read-Proofs $recordPath
    # A table that is not there holds nothing to try; one that is there and does not read is refused.
    if (-not $table.There -and (Test-Path -LiteralPath $recordPath -PathType Leaf)) { Write-Host "test-proofs: not tried: $recordLeaf does not read: $($table.Why)."; exit 2 }
    $toTry = @(Get-NewProofs $workBase)
    if ($toTry.Count -eq 0) {
        Write-Host "test-proofs: nothing to try since ${short}: no entry of $recordLeaf was added or changed, and none names a test method the work added or changed."
        exit 0
    }
    foreach ($one in $toTry) { Write-Host "try: $((Get-EntryTests $one.Entry) -join ', '): $($one.Why)" }
    $folder = Join-Path ([IO.Path]::GetTempPath()) 'axkit-work'
    [void][IO.Directory]::CreateDirectory($folder)
    $newFile = Join-Path $folder ('proofs-new-' + [Guid]::NewGuid().ToString('N') + '.json')
    [IO.File]::WriteAllText($newFile, (ConvertTo-Json -InputObject ([ordered]@{ entries = @($toTry | ForEach-Object { $_.Entry }) }) -Depth 10), (New-Object Text.UTF8Encoding($false)))
    try { $tried = Invoke-ProofTry $newFile "the $($toTry.Count) entries of $recordLeaf added or changed since $short" }
    finally { Remove-Item -LiteralPath $newFile -Force -ErrorAction SilentlyContinue }
    exit $tried
}

# ---- -Against: faults tried against test classes ----
if ($Against -ne '') {
    if (-not (Test-Path -LiteralPath $Against -PathType Leaf)) { Write-Host "No file $Against with the faults to try."; exit 2 }
    try { $givenFaults = [IO.File]::ReadAllText([IO.Path]::GetFullPath($Against), [Text.Encoding]::UTF8) | ConvertFrom-Json }
    catch { Write-Host "test-proofs: not tried: $Against does not read as JSON: $($_.Exception.Message)."; exit 2 }
    $givenClasses = @(@($givenFaults.classes) | ForEach-Object { "$_".Trim() } | Where-Object { $_ })
    $givenRunner = if ($null -ne $givenFaults.PSObject.Properties['runner']) { "$($givenFaults.runner)".Trim().Replace('\', '/') } else { '' }
    $givenList = @(@($givenFaults.faults) | Where-Object { $null -ne $_ })
    $classPattern = New-Object regex '^([A-Za-z0-9_.]+)/(\w+)$'
    $againstProblems = New-Object System.Collections.Generic.List[string]
    if ($givenClasses.Count -eq 0 -and $givenRunner -eq '') { $againstProblems.Add("$Against names no class: <Project>.Tests/<Class> each, in classes.") }
    foreach ($one in $givenClasses) { if (-not $classPattern.IsMatch($one)) { $againstProblems.Add("$Against names '$one', which is not <Project>.Tests/<Class>.") } }
    if ($givenList.Count -eq 0) { $againstProblems.Add("$Against holds no fault to try.") }
    $againstIds = @{}
    $fileTexts = @{}
    foreach ($fault in $givenList) {
        $id = "$($fault.id)".Trim()
        if (-not $id) { $againstProblems.Add('A fault has no id.'); continue }
        if ($againstIds.ContainsKey($id)) { $againstProblems.Add("The fault $id is written twice.") }
        $againstIds[$id] = $true
        $made = @(@($fault.fault) | Where-Object { $null -ne $_ })
        if ($made.Count -eq 0) { $againstProblems.Add("The fault $id has no change.") }
        foreach ($change in $made) {
            $file = "$($change.file)".Replace('\', '/')
            if (-not $file.Trim() -or $file.Contains('..') -or [IO.Path]::IsPathRooted($file)) { $againstProblems.Add("The fault $id changes the file '$file': a path from the repository's top, without '..'."); continue }
            if ($file.TrimStart('.', '/').StartsWith('tests/', [StringComparison]::OrdinalIgnoreCase)) { $againstProblems.Add("The fault $id plants its fault in $file, under tests/: a fault lies in what the tests hold, never in the tests."); continue }
            if ($null -eq $change.PSObject.Properties['find'] -or $null -eq $change.PSObject.Properties['put'] -or -not "$($change.find)") { $againstProblems.Add("The fault $id finds an empty text or puts nothing in $file."); continue }
            if (-not $fileTexts.ContainsKey($file)) {
                $at = Join-Path $root ($file -replace '/', '\')
                $fileTexts[$file] = if (Test-Path -LiteralPath $at -PathType Leaf) { [IO.File]::ReadAllText($at).Replace("`r`n", "`n") } else { $null }
            }
            if ($null -eq $fileTexts[$file]) { $againstProblems.Add("The fault $id changes $file, which is not in the repository."); continue }
            if (-not $fileTexts[$file].Contains("$($change.find)".Replace("`r`n", "`n"))) { $againstProblems.Add("The fault $id finds in $file a text it does not hold, '$($change.find)'.") }
        }
    }
    if ($givenRunner -ne '' -and ($givenRunner.Contains('..') -or [IO.Path]::IsPathRooted($givenRunner) -or -not (Test-Path -LiteralPath (Join-Path $root ($givenRunner -replace '/', '\')) -PathType Leaf))) { $againstProblems.Add("The runner '$givenRunner' is no script of the repository.") }
    if ($againstProblems.Count -gt 0) {
        $againstProblems | ForEach-Object { Write-Host $_ }
        Write-Host "test-proofs: not tried, $($againstProblems.Count) thing(s) to correct in the faults of $Against."
        exit 1
    }

    . (Join-Path $root 'tools\run-folder.ps1')
    . (Join-Path $root 'tools\test-slot.ps1')
    if ($givenRunner -eq '') {
        . (Join-Path $root 'tools\own-desktop.ps1')
        . (Join-Path $root 'tools\build-kind.ps1')
    }
    $runFolder = Get-RunFolder $root 'axkit-against'
    $copyRoot = Join-Path $runFolder 'axkit'
    $resultsFolder = Join-Path $runFolder 'results'
    $utf8 = New-Object Text.UTF8Encoding($false)

    function Invoke-CopyGit([string[]]$Arguments) {
        $ErrorActionPreference = 'Continue'
        & git -C $copyRoot @Arguments 2>&1 | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "git $($Arguments -join ' ') in the copy failed" }
    }

    # The fault planted in the copy: each change's first find replaced; the files' bytes as they were come back.
    function Set-CopyFault($Changes, $Saved) {
        foreach ($change in @($Changes)) {
            $path = [IO.Path]::GetFullPath((Join-Path $copyRoot ("$($change.file)" -replace '/', '\')))
            if (-not $path.StartsWith([IO.Path]::GetFullPath($copyRoot) + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "the path '$($change.file)' leaves the copy" }
            if (-not $Saved.ContainsKey($path)) { $Saved[$path] = [IO.File]::ReadAllBytes($path) }
            $bytes = [IO.File]::ReadAllBytes($path)
            $marked = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
            $skip = if ($marked) { 3 } else { 0 }
            $text = $utf8.GetString($bytes, $skip, $bytes.Length - $skip)
            $find = "$($change.find)"
            $put = "$($change.put)"
            if ($text.Contains("`r`n")) { $find = $find.Replace("`r`n", "`n").Replace("`n", "`r`n"); $put = $put.Replace("`r`n", "`n").Replace("`n", "`r`n") }
            $at = $text.IndexOf($find, [StringComparison]::Ordinal)
            if ($at -lt 0) { throw "the fault cannot be applied: $($change.file) does not hold the text to replace" }
            $written = $utf8.GetBytes($text.Substring(0, $at) + $put + $text.Substring($at + $find.Length))
            if ($marked) { $written = [byte[]](@(0xEF, 0xBB, 0xBF) + $written) }
            [IO.File]::WriteAllBytes($path, $written)
        }
    }

    function Restore-CopyFault($Saved) {
        foreach ($path in @($Saved.Keys)) { [IO.File]::WriteAllBytes($path, [byte[]]$Saved[$path]) }
    }

    $builtProjects = @{}
    function Build-CopyProject([string]$Project) {
        $ErrorActionPreference = 'Continue'
        Push-Location -LiteralPath $copyRoot
        try { $lines = @(& dotnet build "tests\$Project\$Project.csproj" --configuration (Get-BuildKind 'play') --nologo -v q 2>&1 | ForEach-Object { "$_" }) ; $code = $LASTEXITCODE }
        finally { Pop-Location }
        if ($code -ne 0) { return "the build of $Project in the copy failed: $((@($lines | Where-Object { $_ -match 'error' }) | Select-Object -First 3) -join ' | ')" }
        return ''
    }

    # The classes run on the copy as it stands: Failed names what failed, Ran counts what ran, Said is the reason when
    # nothing could be run.
    function Invoke-AgainstClasses {
        $failed = New-Object System.Collections.Generic.List[string]
        $ran = 0
        if ($givenRunner -ne '') {
            $ErrorActionPreference = 'Continue'
            $lines = @(& $powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $copyRoot ($givenRunner -replace '/', '\')) 2>&1 | ForEach-Object { "$_" })
            $code = $LASTEXITCODE
            $ErrorActionPreference = 'Stop'
            $first = (@($lines | Where-Object { $_.Trim() }) | Select-Object -First 1)
            if ($code -ne 0) { $failed.Add("the runner ended with exit $code $first") }
            return [pscustomobject]@{ Ran = 1; Failed = $failed.ToArray(); Said = '' }
        }
        $byProject = @{}
        foreach ($one in $givenClasses) { $parts = $classPattern.Match($one); $project = $parts.Groups[1].Value; if (-not $byProject.ContainsKey($project)) { $byProject[$project] = @() }; $byProject[$project] += $parts.Groups[2].Value }
        $outerRun = $env:AXKIT_TEST_RUN
        foreach ($project in @($byProject.Keys)) {
            $name = 'r' + [Guid]::NewGuid().ToString('N').Substring(0, 12) + '.trx'
            $filter = (@($byProject[$project]) | ForEach-Object { "FullyQualifiedName~.$_." }) -join '|'
            Push-Location -LiteralPath $copyRoot
            try {
                $env:AXKIT_TEST_RUN = if ($outerRun) { $outerRun } else { 'ag' + [Guid]::NewGuid().ToString('N').Substring(0, 8) }
                $lines = @(Invoke-OnOwnDesktop dotnet test "tests\$project\$project.csproj" --configuration (Get-BuildKind 'play') --no-build --nologo -v q --filter $filter --logger "trx;LogFileName=$name" --results-directory $resultsFolder)
            } finally {
                if ($outerRun) { $env:AXKIT_TEST_RUN = $outerRun } else { Remove-Item Env:AXKIT_TEST_RUN -ErrorAction SilentlyContinue }
                Pop-Location
            }
            $trx = Join-Path $resultsFolder $name
            if (-not (Test-Path -LiteralPath $trx)) { return [pscustomobject]@{ Ran = 0; Failed = @(); Said = "no test of $project ran in the copy: $((@($lines | Where-Object { $_.Trim() }) | Select-Object -First 2) -join ' | ')" } }
            $xml = New-Object System.Xml.XmlDocument
            $xml.Load($trx)
            foreach ($result in @($xml.GetElementsByTagName('UnitTestResult'))) {
                $ran++
                if ($result.GetAttribute('outcome') -eq 'Failed') { $failed.Add($result.GetAttribute('testName')) }
            }
            Remove-Item -LiteralPath $trx -Force
        }
        return [pscustomobject]@{ Ran = $ran; Failed = $failed.ToArray(); Said = '' }
    }

    Write-Host "Copying the repository into $copyRoot ..."
    if (Test-Path -LiteralPath $runFolder) { Remove-Item -LiteralPath $runFolder -Recurse -Force }
    [void][IO.Directory]::CreateDirectory($copyRoot)
    [void][IO.Directory]::CreateDirectory($resultsFolder)
    $ErrorActionPreference = 'Continue'
    $listed = (& git -C $root ls-files -z --cached --others --exclude-standard 2>$null) -join ''
    $listedCode = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    if ($listedCode -ne 0) { Write-Host 'test-proofs: not tried: git ls-files failed in the checkout.'; exit 1 }
    foreach ($relative in @($listed.Split([char]0) | Where-Object { $_ })) {
        $from = Join-Path $root ($relative -replace '/', '\')
        if (-not (Test-Path -LiteralPath $from -PathType Leaf)) { continue }
        $to = Join-Path $copyRoot ($relative -replace '/', '\')
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $to))
        [IO.File]::Copy($from, $to, $true)
    }
    Invoke-CopyGit @('init', '-q')
    Invoke-CopyGit @('config', 'core.autocrlf', 'false')
    Invoke-CopyGit @('add', '-A')
    Invoke-CopyGit @('-c', 'user.name=test-proofs', '-c', 'user.email=test-proofs', '-c', 'commit.gpgsign=false', 'commit', '-q', '-m', 'The copy of the against run')

    # One of the computer's test-run slots, as planted-faults.ps1 takes it; none within a test run, whose slot is held.
    $slots = @()
    $slot = -1
    $withinRun = [bool]$env:AXKIT_TEST_RUN
    if (-not $withinRun) {
        $slots = [System.Threading.Mutex[]]@(1..$testRuns | ForEach-Object { New-Object System.Threading.Mutex($false, ('AxKit.TestRun.' + $_)) })
        $slotNames = @(1..$testRuns | ForEach-Object { Get-TestSlotName $_ })
        $slotHolder = New-LockHolder 'test-proofs.ps1' $root
    }
    $killed = 0
    $survived = 0
    $notTried = 0
    $cleanFailed = $false
    try {
        if (-not $withinRun) {
            $slot = Wait-AnyLock $slots ([TimeSpan]::Zero) $slotNames $slotHolder
            if ($slot -lt 0) {
                Write-Host "Waiting for a test run on this computer to end: $testRuns test runs go on at once."
                $slot = Wait-AnyLock $slots ([TimeSpan]::FromMinutes(180)) $slotNames $slotHolder
                if ($slot -lt 0) { Write-Host 'test-proofs: not tried: no test run on this computer ended within 180 minutes.'; exit 1 }
            }
        }
        if ($givenRunner -eq '') {
            foreach ($project in @($givenClasses | ForEach-Object { $classPattern.Match($_).Groups[1].Value } | Select-Object -Unique)) {
                $broken = Build-CopyProject $project
                if ($broken) { Write-Host "test-proofs: not tried: $broken"; exit 1 }
            }
        }
        $clean = Invoke-AgainstClasses
        if ($clean.Said) { Write-Host "test-proofs: not tried: $($clean.Said)"; $cleanFailed = $true }
        elseif ($clean.Failed.Count -gt 0) { Write-Host "test-proofs: not tried: the classes fail without a fault: $((@($clean.Failed) | Select-Object -First 3) -join ', ')."; $cleanFailed = $true }
        else {
            foreach ($fault in $givenList) {
                $id = "$($fault.id)".Trim()
                $saved = @{}
                $said = ''
                $isCode = $false
                try {
                    Set-CopyFault $fault.fault $saved
                    Invoke-CopyGit @('add', '-A')
                    $isCode = @(@($fault.fault) | Where-Object { "$($_.file)" -match '\.(cs|csproj)$' }).Count -gt 0
                    if ($isCode -and $givenRunner -eq '') {
                        foreach ($project in @($givenClasses | ForEach-Object { $classPattern.Match($_).Groups[1].Value } | Select-Object -Unique)) {
                            $broken = Build-CopyProject $project
                            if ($broken) { throw $broken }
                        }
                    }
                    $result = Invoke-AgainstClasses
                    if ($result.Said) { $said = $result.Said }
                    elseif ($result.Failed.Count -gt 0) { $killed++; Write-Host "killed: ${id}: $((@($result.Failed) | Select-Object -First 2) -join ', ')" }
                    else { $survived++; Write-Host "survived: ${id}: every test passed with the fault planted" }
                } catch { $said = "$($_.Exception.Message)" }
                finally {
                    Restore-CopyFault $saved
                    try { Invoke-CopyGit @('add', '-A') } catch { }
                    if ($isCode -and $givenRunner -eq '') {
                        foreach ($project in @($givenClasses | ForEach-Object { $classPattern.Match($_).Groups[1].Value } | Select-Object -Unique)) { [void](Build-CopyProject $project) }
                    }
                }
                if ($said) { $notTried++; Write-Host "not tried: ${id}: $said" }
            }
        }
    } finally {
        if ($slot -ge 0) { Remove-LockHolder $slotNames[$slot]; $slots[$slot].ReleaseMutex() }
        $slots | ForEach-Object { $_.Dispose() }
        if ($givenRunner -eq '') { & dotnet build-server shutdown 2>&1 | Out-Null }
        Remove-Item -LiteralPath $runFolder -Recurse -Force -ErrorAction SilentlyContinue
    }
    if ($cleanFailed) { exit 1 }
    Write-Host "test-proofs: against $($givenClasses.Count) class(es): $killed killed, $survived survived, $notTried not tried."
    if ($notTried -gt 0) { exit 1 }
    exit 0
}

# ---- -Inventory ----
if ($Inventory) {
    $table = Read-Proofs $recordPath
    $proved = @{}
    foreach ($entry in @($table.Entries)) {
        foreach ($name in @(Get-EntryTests $entry)) {
            $parts = $namePattern.Match($name)
            if ($parts.Success) { $proved["$($parts.Groups[1].Value)/$($parts.Groups[2].Value)"] = $true }
        }
    }
    $testsFolder = Join-Path $root 'tests'
    $totalClasses = 0
    $totalMethods = 0
    $openClasses = 0
    $openMethods = 0
    foreach ($folder in @(Sort-Ordinal @(Get-ChildItem -LiteralPath $testsFolder -Directory | Where-Object { @(Get-ChildItem -LiteralPath $_.FullName -File -Filter '*.csproj').Count -gt 0 } | ForEach-Object { $_.Name }))) {
        $byClass = @{}
        foreach ($file in @(Get-ChildItem -LiteralPath (Join-Path $testsFolder $folder) -Recurse -File -Filter '*.cs' | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })) {
            foreach ($method in @(Get-TestMethods ([IO.File]::ReadAllText($file.FullName)))) {
                if (-not $byClass.ContainsKey($method.Class)) { $byClass[$method.Class] = 0 }
                $byClass[$method.Class]++
            }
        }
        $lines = New-Object System.Collections.Generic.List[string]
        $projectMethods = 0
        foreach ($class in @(Sort-Ordinal @($byClass.Keys))) {
            $totalClasses++
            $totalMethods += $byClass[$class]
            if ($proved.ContainsKey("$folder/$class")) { continue }
            $openClasses++
            $openMethods += $byClass[$class]
            $projectMethods += $byClass[$class]
            $lines.Add("  ${class}: $($byClass[$class])")
        }
        if ($lines.Count -eq 0) { continue }
        Write-Host "${folder}: $($lines.Count) class(es) without any proof, $projectMethods test method(s)"
        $lines | ForEach-Object { Write-Host $_ }
    }
    Write-Host "test-proofs: $openClasses test classes and $openMethods test methods have no proof at all, of $totalClasses classes and $totalMethods methods."
    exit 0
}

# ---- -Random: the placeholder of the random class ----
$table = Read-Proofs $recordPath
$fixed = @(@($table.Entries) | Where-Object { "$($_.kind)" -eq 'fixed' -and @(Get-EntryTests $_) -contains $Random })
if ($fixed.Count -eq 0) { Write-Host "No fixed entry of $recordLeaf names $Random`: -Random plants its changes in the files a fixed entry of the test names."; exit 2 }
if ($Count -lt 1) { Write-Host 'Give -Count 1 or more.'; exit 2 }
$builds = @($fixed | Where-Object { $_.build -eq $true }).Count -gt 0
$files = @(Sort-Ordinal @($fixed | ForEach-Object { @($_.fault) } | Where-Object { $null -ne $_ -and ($null -ne $_.PSObject.Properties['find'] -or $null -ne $_.PSObject.Properties['append']) } | ForEach-Object { "$($_.file)".Replace('\', '/') } | Select-Object -Unique))
$turned = [ordered]@{ ' == ' = ' != '; ' != ' = ' == '; ' <= ' = ' > '; ' >= ' = ' < '; ' < ' = ' >= '; ' > ' = ' <= '; ' -eq ' = ' -ne '; ' -ne ' = ' -eq '; ' -lt ' = ' -ge '; ' -ge ' = ' -lt '; ' -gt ' = ' -le '; ' -le ' = ' -gt ' }
$candidates = New-Object System.Collections.Generic.List[object]
foreach ($file in $files) {
    $full = Join-Path $root ($file -replace '/', '\')
    if (-not (Test-Path -LiteralPath $full -PathType Leaf)) { continue }
    $number = 0
    foreach ($line in [IO.File]::ReadAllLines($full)) {
        $number++
        $trimmed = $line.Trim()
        if ($trimmed.Length -lt 4 -or $trimmed.StartsWith('//') -or $trimmed.StartsWith('#') -or $trimmed.StartsWith('[') -or $trimmed -match '^[{}()\[\];,]+$') { continue }
        foreach ($from in $turned.Keys) {
            if ($line.Contains($from)) { $candidates.Add([pscustomobject]@{ File = $file; Number = $number; Find = $line; Put = $line.Replace($from, $turned[$from]); What = "'$($from.Trim())' turned to '$($turned[$from].Trim())'" }); break }
        }
        $digits = [regex]::Match($line, '(?<![\w.])(\d+)(?![\w.])')
        if ($digits.Success) { $candidates.Add([pscustomobject]@{ File = $file; Number = $number; Find = $line; Put = $line.Substring(0, $digits.Index) + ([long]$digits.Value + 1) + $line.Substring($digits.Index + $digits.Length); What = "$($digits.Value) changed to $([long]$digits.Value + 1)" }) }
        $quoted = [regex]::Match($line, '"([^"\\]+)"')
        if ($quoted.Success) { $candidates.Add([pscustomobject]@{ File = $file; Number = $number; Find = $line; Put = $line.Substring(0, $quoted.Index + 1) + $quoted.Groups[1].Value + 'x' + $line.Substring($quoted.Index + $quoted.Length - 1); What = 'a string changed' }) }
        $candidates.Add([pscustomobject]@{ File = $file; Number = $number; Find = $line; Put = ''; What = 'the line removed' })
    }
}
if ($candidates.Count -eq 0) { Write-Host "The files of $Random's fixed entries hold no line to change: $($files -join ', ')."; exit 2 }
$seed = [Environment]::TickCount
$dice = New-Object System.Random($seed)
# A shuffle of the candidates' numbers (Fisher and Yates), the first n taken.
$order = [int[]](0..($candidates.Count - 1))
for ($at = $order.Length - 1; $at -gt 0; $at--) {
    $other = $dice.Next($at + 1)
    $kept = $order[$at]; $order[$at] = $order[$other]; $order[$other] = $kept
}
$chosen = @($order | Select-Object -First $Count | ForEach-Object { $candidates[$_] })
$planted = @()
$number = 0
foreach ($change in $chosen) {
    $number++
    $planted += [ordered]@{ kind = 'fixed'; test = $Random; fault = @([ordered]@{ file = $change.File; find = $change.Find; put = $change.Put }); build = $builds; why = "random $number, $($change.File):$($change.Number), $($change.What)" }
}
$folder = Join-Path ([IO.Path]::GetTempPath()) 'axkit-work'
[void][IO.Directory]::CreateDirectory($folder)
$plantedFile = Join-Path $folder ('random-' + [Guid]::NewGuid().ToString('N') + '.json')
[IO.File]::WriteAllText($plantedFile, (ConvertTo-Json -InputObject ([ordered]@{ entries = $planted }) -Depth 8), (New-Object Text.UTF8Encoding($false)))
Write-Host "random (seed $seed): $($chosen.Count) change(s) of $($candidates.Count) candidates, each planted alone in a copy, $Random run on each."
try { $run = Invoke-Script 'tools\planted-faults.ps1' @('-Proofs', $plantedFile) }
finally { Remove-Item -LiteralPath $plantedFile -Force -ErrorAction SilentlyContinue }
$caught = 0
$missed = 0
foreach ($line in @($run.Lines)) {
    $one = [regex]::Match("$line", '^(proved|NOT PROVED): test-proof .*?\((random \d+, [^)]*)\): (.*)$')
    if (-not $one.Success) { continue }
    if ($one.Groups[1].Value -eq 'proved') { $caught++; Write-Host "caught: $($one.Groups[2].Value)" }
    else { $missed++; Write-Host "NOT CAUGHT: $($one.Groups[2].Value): $($one.Groups[3].Value)" }
}
if ($caught + $missed -eq 0) { @($run.Lines | Select-Object -Last 5) | ForEach-Object { Write-Host $_ } }
Write-Host "random (a placeholder): $($chosen.Count) change(s) planted, $caught caught, $missed not caught; it gates nothing and keeps no record."
exit 0
