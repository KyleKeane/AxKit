<#
.SYNOPSIS
Prints the map of axKit's rules and what holds each of them, or answers what one check holds (-Holder), or checks
the map against the repository, both ways (-Check).

.DESCRIPTION
The maintainer, 2026-12-16: before a check is pruned or merged, "double check the wider context to ensure things are
not more important than they might seem", and tools that make the process easy to analyse. This is the map read
first. Its sources:

  - docs\axKit\rules.json: the closed list of rules (id, kind, the rule's words, where it is stated), and under each
    rule everything other than a test class that holds it: a script, a hook, a row of the assistant's guard, a file
    of the build, a workflow of GitHub, or care alone (with the document that asks for the care);
  - the test classes themselves: a class says what it holds with [Trait("Holds", "<rule id>")] above its
    declaration, one line for each rule. dotnet test --filter Holds=<id> runs the tests of one rule.

The page: each rule under its kind, with its holders and when each runs; then the rules held by one check alone
(that check is never pruned) and the rules held by care alone (candidates for a check).

  -Rule <id>       one rule alone
  -Kind <kind>     the rules of one kind (security, privacy, product, structure, documents, procedure)
  -Holder <words>  the question before a prune: every check whose name holds the words, the rules it holds, and
                   what else holds each of them

-List prints no page: one line for each rule and each of its holders, "<rule id><tab><kind><tab><holder>", the kind
one of test, hook, script, guard, file, github and care, the holder as rules.json names it (a test class as
"<project>/<class>", a row of the guard as "G1"). tools\planted-faults.ps1 reads it, so that the record of the
planted faults is held to this map and to nothing of its own.

-Check prints no page. It fails, with a line for each thing to correct, when:
  - a rule lacks its id, kind, words or where it is stated, or two rules share an id;
  - a holder named in the file is not in the repository (a script, a hook, a file, a row of the guard's table);
  - a test class names a rule the list does not have;
  - a test class reads the repository itself (SourceTexts, or AxKit.sln by name) and says nothing of what it holds
    (a class whose file the assistant's guard keeps to the maintainer's approval is named in the file instead, as a
    holder of the kind "test");
  - a script that takes -Check, a git hook or a row of the guard's table is named under no rule;
  - a rule has no holder at all.
tools\pages.ps1 runs -Check among the quick checks. Nothing is written to disk. The script stays ASCII.

.EXAMPLE
  .\tools\rules.ps1                      the whole map
  .\tools\rules.ps1 -Kind security       the security rules and what holds them
  .\tools\rules.ps1 -Holder PrivacyTests what PrivacyTests holds, and what else holds it
  .\tools\rules.ps1 -Check               the map against the repository
  .\tools\rules.ps1 -List                every rule and holder, one line each, for other scripts

.ROLE
  Group: find
  For: builder, coordinator
  Example: .\tools\rules.ps1 -Holder PrivacyTests
#>
[CmdletBinding()]
param([switch]$Check, [string]$Rule = '', [string]$Kind = '', [string]$Holder = '', [switch]$List)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $root 'tools\ordinal.ps1')
$data = [IO.File]::ReadAllText((Join-Path $root 'docs\axKit\rules.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
$problems = New-Object System.Collections.Generic.List[string]

# ---- the list of rules ----
$ids = @{}
foreach ($entry in @($data.rules)) {
    foreach ($field in 'id', 'kind', 'stated', 'rule') {
        if (-not "$($entry.$field)".Trim()) { $problems.Add("A rule has no $field (its id: '$($entry.id)').") }
    }
    if ($ids.ContainsKey("$($entry.id)")) { $problems.Add("The rule '$($entry.id)' is written twice.") }
    $ids["$($entry.id)"] = $true
    if (@($data.kinds) -notcontains "$($entry.kind)") { $problems.Add("The rule '$($entry.id)' has the kind '$($entry.kind)', which is not one of the file's kinds.") }
}

# ---- what holds a rule: one line of the map each ----
# Name: what it is called; Sort: its kind's place in a rule's list; When: when it runs; What: what it holds there.
$holders = New-Object System.Collections.Generic.List[object]

# The test classes: a file of a test project is one class by this repository's habit, named by its file.
$testFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'tests') -Filter '*.cs' -Recurse -File |
    Where-Object { $_.FullName -notmatch '\\(bin|obj|Shared)\\' -and $_.FullName -match '\\tests\\[A-Za-z.]+\.Tests\\' })
# A test class whose file the assistant's guard keeps to the maintainer's approval (GuardTests) is named in the file
# instead, as a holder of the kind "test", and needs no line of its own.
$namedTests = @{}
foreach ($entry in @($data.rules)) {
    foreach ($other in @($entry.others)) { if ("$($other.kind)" -eq 'test') { $namedTests["$($other.name)"] = $true } }
}
$testCount = 0
foreach ($file in @(Sort-Ordinal $testFiles { $_.FullName })) {
    $text = [IO.File]::ReadAllText($file.FullName)
    $project = ($file.FullName.Substring($root.Length + 1) -split '\\')[1]
    $name = "$project/$([IO.Path]::GetFileNameWithoutExtension($file.Name))"
    $held = @([regex]::Matches($text, '\[Trait\("Holds",\s*"([^"]+)"\)\]') | ForEach-Object { $_.Groups[1].Value })
    $readsRepository = $text.Contains('SourceTexts.') -or $text.Contains('AxKit.sln')
    if ($held.Count -eq 0) {
        if ($namedTests.ContainsKey($name)) { $testCount++; continue }
        if ($readsRepository) { $problems.Add("$name reads the repository and says nothing of what it holds: add [Trait(""Holds"", ""<a rule of docs\axKit\rules.json>"")] above the class.") }
        continue
    }
    $testCount++
    $slow = $text.Contains('[Trait("Speed", "Slow")]')
    foreach ($id in $held) {
        if (-not $ids.ContainsKey($id)) { $problems.Add("$name says it holds '$id', which is no rule of docs\axKit\rules.json."); continue }
        $holders.Add([pscustomobject]@{
            Id = $id; Name = $name; Sort = 0; Care = $false; Kind = 'test'; Named = $name
            When = $(if ($slow) { 'the slow set: GitHub at every push, here with test.ps1 -All' } else { 'the tests: here after a change to it, GitHub at every push' })
            What = ''
        })
    }
}

# Everything else, named in the file under its rule.
$guardText = [IO.File]::ReadAllText((Join-Path $root 'tools\hooks\claude-guard.json'))
$guardRows = @([regex]::Matches($guardText, '"id":\s*"(G\d+)"') | ForEach-Object { $_.Groups[1].Value })
$order = @{ 'test' = 0; 'hook' = 1; 'script' = 2; 'guard' = 3; 'file' = 4; 'github' = 5; 'care' = 6 }
$named = @{}
foreach ($entry in @($data.rules)) {
    foreach ($other in @($entry.others)) {
        $label = "The rule '$($entry.id)'"
        foreach ($field in 'kind', 'name', 'when', 'what') {
            if (-not "$($other.$field)".Trim()) { $problems.Add("$label names a holder without its $field ('$($other.name)').") }
        }
        $otherKind = "$($other.kind)"
        if (-not $order.ContainsKey($otherKind)) { $problems.Add("$label names '$($other.name)' as a '$otherKind': the kinds are test, hook, script, guard, file, github and care."); continue }
        if ($otherKind -eq 'guard') {
            if ($guardRows -notcontains "$($other.name)") { $problems.Add("$label names the guard's row $($other.name), which tools\hooks\claude-guard.json does not have.") }
        }
        elseif ($otherKind -eq 'test') {
            if (-not (Test-Path -LiteralPath (Join-Path $root ("tests\$($other.name).cs" -replace '/', '\')))) { $problems.Add("$label names the test class $($other.name), which is not under tests.") }
        }
        elseif (-not (Test-Path -LiteralPath (Join-Path $root ("$($other.name)" -replace '/', '\')))) {
            $problems.Add("$label names $($other.name), which is not in the repository.")
        }
        $named["$($other.name)"] = $true
        $shown = if ($otherKind -eq 'guard') { "the assistant's guard, row $($other.name)" } elseif ($otherKind -eq 'care') { "care, asked for by $($other.name)" } else { "$($other.name)" }
        $holders.Add([pscustomobject]@{
            Id = "$($entry.id)"; Name = $shown; Sort = $order[$otherKind]; Care = ($otherKind -eq 'care'); Kind = $otherKind; Named = "$($other.name)"
            When = "$($other.when)"; What = "$($other.what)"
        })
    }
}

# The other way: a check that exists and that no rule names. A script is a check when it takes -Check.
$scriptFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'tools') -Filter '*.ps1' -File) + @(Get-ChildItem -LiteralPath $root -Filter '*.ps1' -File)
foreach ($file in @(Sort-Ordinal $scriptFiles { $_.FullName })) {
    $tokens = $null
    $faults = $null
    $tree = [System.Management.Automation.Language.Parser]::ParseFile($file.FullName, [ref]$tokens, [ref]$faults)
    if ($null -eq $tree.ParamBlock) { continue }
    $takesCheck = @($tree.ParamBlock.Parameters | Where-Object { $_.Name.VariablePath.UserPath -eq 'Check' }).Count -gt 0
    $relative = $file.FullName.Substring($root.Length + 1) -replace '\\', '/'
    if ($takesCheck -and -not $named.ContainsKey($relative)) { $problems.Add("$relative takes -Check and no rule of docs\axKit\rules.json names it: say under a rule what it holds.") }
}
foreach ($file in @(Get-ChildItem -LiteralPath (Join-Path $root 'tools\hooks') -File | Where-Object { $_.Extension -eq '' })) {
    if (-not $named.ContainsKey("tools/hooks/$($file.Name)")) { $problems.Add("The hook tools/hooks/$($file.Name) is named under no rule of docs\axKit\rules.json.") }
}
foreach ($row in $guardRows) {
    if (-not $named.ContainsKey($row)) { $problems.Add("The guard's row $row is named under no rule of docs\axKit\rules.json.") }
}

# A rule nothing holds.
$byRule = @{}
foreach ($one in $holders) {
    if (-not $byRule.ContainsKey($one.Id)) { $byRule[$one.Id] = New-Object System.Collections.Generic.List[object] }
    $byRule[$one.Id].Add($one)
}
foreach ($entry in @($data.rules)) {
    if (-not $byRule.ContainsKey("$($entry.id)")) { $problems.Add("The rule '$($entry.id)' has no holder: name the check that holds it, or care with the document that asks for it.") }
}

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host $_ }
    Write-Host "docs\axKit\rules.json does not hold: $($problems.Count) thing(s) to correct."
    exit 1
}

if ($List) {
    foreach ($line in @(Sort-Ordinal @($holders | ForEach-Object { "$($_.Id)`t$($_.Kind)`t$($_.Named)" } | Select-Object -Unique))) { $line }
    exit 0
}

$alone = @(@($data.rules) | Where-Object { @($byRule["$($_.id)"] | Where-Object { -not $_.Care }).Count -eq 1 })
$careOnly = @(@($data.rules) | Where-Object { @($byRule["$($_.id)"] | Where-Object { -not $_.Care }).Count -eq 0 })
if ($Check) {
    $others = @($holders | Where-Object { $_.Sort -gt 0 }).Count
    Write-Host "docs/axKit/rules.json holds: $(@($data.rules).Count) rules, held by $testCount test classes and $others other checks; $($alone.Count) held by one check alone, $($careOnly.Count) by care alone."
    exit 0
}

function Format-Holder($Shown) {
    $what = if ("$($Shown.What)".Trim()) { ": $($Shown.What)" } else { '' }
    return "- $($Shown.Name) ($($Shown.When))$what"
}
# The list goes through a pipeline first: Windows PowerShell 5.1 fails on @( ) around a generic list of objects
# ("Argument types do not match").
function Get-Ordered($Many) { return @(Sort-Ordinal @($Many | ForEach-Object { $_ }) { "{0}`t{1}" -f $_.Sort, $_.Name }) }

# ---- the question before a prune ----
if ($Holder -ne '') {
    $found = @($holders | Where-Object { $_.Name -like "*$Holder*" })
    if ($found.Count -eq 0) { "No check whose name holds '$Holder' holds a rule. A test class that holds none of the rules holds the behaviour its tests name, and nothing more."; exit 0 }
    foreach ($name in @(Sort-Ordinal @($found | ForEach-Object { $_.Name } | Select-Object -Unique))) {
        "# $name"
        foreach ($one in @($found | Where-Object { $_.Name -eq $name })) {
            $entry = @($data.rules) | Where-Object { $_.id -eq $one.Id }
            $rest = @(Get-Ordered @($byRule[$one.Id] | Where-Object { $_.Name -ne $name }))
            ''
            "Holds '$($one.Id)' ($($entry.kind); $($entry.stated)): $($entry.rule)"
            if ($rest.Count -eq 0) { 'Nothing else holds this rule: this check is not pruned.' }
            else {
                "What else holds this rule ($($rest.Count)):"
                $rest | ForEach-Object { Format-Holder $_ }
            }
        }
        ''
    }
    exit 0
}

# ---- the page ----
'# The rules of axKit and what holds them'
''
"$($data.about)"
foreach ($group in @($data.kinds)) {
    if ($Kind -ne '' -and $group -ne $Kind) { continue }
    $ofKind = @(@($data.rules) | Where-Object { $_.kind -eq $group -and ($Rule -eq '' -or $_.id -eq $Rule) })
    if ($ofKind.Count -eq 0) { continue }
    ''
    "## Rules of the kind: $group"
    foreach ($entry in $ofKind) {
        $ofRule = @(Get-Ordered $byRule["$($entry.id)"])
        ''
        "### $($entry.id) (held by $($ofRule.Count))"
        ''
        "$($entry.rule) Stated: $($entry.stated)."
        ''
        $ofRule | ForEach-Object { Format-Holder $_ }
    }
}
if ($Rule -eq '' -and $Kind -eq '') {
    ''
    '## Held by one check alone: that check is never pruned'
    ''
    if ($alone.Count -eq 0) { 'None.' }
    foreach ($entry in $alone) { "- $($entry.id): $(@($byRule["$($entry.id)"] | Where-Object { -not $_.Care })[0].Name)" }
    ''
    '## Held by care alone: candidates for a check'
    ''
    if ($careOnly.Count -eq 0) { 'None.' }
    foreach ($entry in $careOnly) { "- $($entry.id): $($entry.rule)" }
}
exit 0
