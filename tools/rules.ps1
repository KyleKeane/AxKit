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

The map is a tree (the maintainer's command of 2026-12-25: every core contract under the values it serves, each held
in five layers). The file's closed list of values comes first, each with its statement and its principle; every
rule names one value and its five layers, in order: (1) the principle, where it is stated; (2) its computable tables,
the data files that encode it; (3) its checks, the test classes that hold it; (4) its tooling, the scripts, hooks,
rows of the guard, files of the build and workflows of GitHub that hold it; (5) the code it governs. The tables and
the code are written in the file as paths; the checks and the tooling come from the holders above. A layer that has
nothing is written as "none: <why or what is missing>".

Beside its layers, which say what holds a rule today, every rule says what holds it in release 6 (its "release6"; the
maintainer, 2026-12-31): the contract tables that will hold it (the file's closed list), or why none can; the check
that takes the place of today's, with its step of docs\axKit\plan.md, or that today's stays, and why; what enforces it,
from the file's closed list; and where nothing holds the rule or a part of it, now or from one step to another, that it
is unheld, with the open item that builds its holder. Care is never a holder.

The page: short at the top, one line for each value with its rules; then each value with each of its rules and their
five layers, every holder with when it runs; then the rules held by one check alone (that check is never pruned) and
the rules held by care alone (candidates for a check).

  -Value <id>      one value alone, with its rules
  -Gaps            every layer written as "none", by rule, and the count of each layer; the points of the details
                   that name no check, by rule (-Check says their number); then, for release 6, every
                   rule that no table can hold, with why, every rule with no next check, every rule that care
                   alone enforces, and what is unheld, now and during the rebuild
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
  - a place where a rule is stated is not there: its file, or the rule, section, heading, paragraph (AX-7.2) or moment
    named of it; what only the maintainer said has its day;
  - a holder named in the file is not in the repository (a script, a hook, a file, a row of the guard's table);
  - a test class names a rule the list does not have;
  - a test class reads the repository itself (SourceTexts, or AxKit.sln by name) and says nothing of what it holds
    (a class whose file the assistant's guard keeps to the maintainer's approval is named in the file instead, as a
    holder of the kind "test");
  - a script that takes -Check, a git hook or a row of the guard's table is named under no rule;
  - a rule has no holder at all, or care alone, and does not say that it is unheld now;
  - a value lacks its id, statement, principle or documents, a document is not in the repository, two values share
    an id, or a value has no rule;
  - a rule names no value of the list, or lacks its tables or its code (a list of paths that exist, or one text
    "none: <why>"), or a path of either is not in the repository;
  - a rule that no test class holds lacks "checks": "none: <why>" in its layers, a rule that no script, hook, row of
    the guard, file of the build or workflow of GitHub holds lacks "tooling": "none: <why>", or either is written
    as none while something holds it;
  - a rule has no "release6", or in it no table of the closed list and no "none: <why>", no next check with its step
    and no "stays: <why>" or "none: <why>", nothing of the closed list that enforces it, or an "unheld" without its
    when, its what or its item.
RulesTreeTests holds the tree as well, among the tests, and that an "unheld" names an open item. tools\pages.ps1 runs -Check among the quick checks. Nothing is written to disk. The script stays ASCII.

.EXAMPLE
  .\tools\rules.ps1                      the whole map
  .\tools\rules.ps1 -Value privacy       the value privacy, its rules and their layers
  .\tools\rules.ps1 -Gaps                every layer that has nothing, and why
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
param([switch]$Check, [string]$Rule = '', [string]$Kind = '', [string]$Holder = '', [switch]$List, [string]$Value = '', [switch]$Gaps)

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

# ---- where each rule is stated ----
$statedTexts = @{}
# The numbers of "3, 4 to 6 and 9", each of them.
function Get-Numbers([string]$Said) {
    return @(foreach ($one in [regex]::Matches($Said, '(\d+)(?: to (\d+))?')) { if ($one.Groups[2].Success) { [int]$one.Groups[1].Value..[int]$one.Groups[2].Value } else { [int]$one.Groups[1].Value } })
}
# The first thing named in "stated" that is not there, or ''. Its parts stand between semicolons; one without a file is of
# the file before it ("CLAUDE.md, Where things are; rule 6").
function Get-StatedProblem([string]$Stated) {
    $numbers = '\d+(?:(?:, | and | to |, and )\d+)*'
    $paragraph = '(?:[A-Z]+-?\d[\d.]*[a-z]?|\d+\.\d[\d.]*)'
    $file = ''
    foreach ($part in @($Stated -split ';\s*')) {
        if ($part -match '^the maintainer\b') { if ($part -notmatch '\d{4}-\d{2}-\d{2}') { return "'$part' has no day" }; continue }
        $rest = $part
        if ($part -match '^\s*(?:[A-Za-z]:[\\/]|[\\/])|\.\.[\\/]') { return "'$part' leads out of the repository" }
        if ($part -cmatch '^([A-Za-z][\w./-]*\.(?:md|json))\b(.*)$') { $file = $Matches[1]; $rest = $Matches[2] }
        if (-not $file) { return "'$part' names no file" }
        if (-not $statedTexts.ContainsKey($file)) {
            $at = Join-Path $root ($file -replace '/', '\')
            $statedTexts[$file] = if (Test-Path -LiteralPath $at -PathType Leaf) { [IO.File]::ReadAllText($at, [Text.Encoding]::UTF8).Replace("`r`n", "`n") } else { $null }
        }
        $words = $statedTexts[$file]
        if ($null -eq $words) { return "$file is not in the repository" }
        $rest = $rest.Trim(' ', ',')
        if (-not $rest) { continue }
        if ($rest -cmatch "^rules? ($numbers)$") {
            foreach ($number in Get-Numbers $Matches[1]) { if ($words -notmatch "(?m)^$number\. ") { return "$file has no rule $number" } }
        }
        elseif ($rest -cmatch '^section (\d[\d.]*)$') { if ($words -notmatch "(?m)^#+ $([regex]::Escape($Matches[1]))(?![\d]|\.\d)") { return "$file has no $rest" } }
        elseif ($rest -cmatch '^the moment ([a-z-]+)$') { if (-not $words.Contains("""id"": ""$($Matches[1])""")) { return "$file has no moment $($Matches[1])" } }
        elseif ($rest -cmatch "^$paragraph(?:(?:, | and | to )$paragraph)*$") {
            foreach ($one in [regex]::Matches($rest, $paragraph)) { if ($words -cnotmatch "(?m)^\s*(?:#+|-) (?:\*\*)?$([regex]::Escape($one.Value))(?![0-9A-Za-z]|\.\d)") { return "$file has no paragraph $($one.Value)" } }
        }
        else {
            # A heading, whole or several with "and" between, and after a comma the numbers under it.
            $under = @()
            if ($rest -match "^(.*\D), ($numbers)$") { $rest = $Matches[1]; $under = @(Get-Numbers $Matches[2]) }
            $find = { param([string]$Heading) [regex]::Match($words, "(?ms)^#+ (?:\d[\d.]* )?$([regex]::Escape($Heading))[ \t]*\n(.*?)(?=^#|\z)") }
            $found = & $find $rest
            if (-not $found.Success) { foreach ($one in ($rest -split ' and ')) { $found = & $find $one; if (-not $found.Success) { return "$file has no heading '$one'" } } }
            foreach ($number in $under) { if ($found.Groups[1].Value -notmatch "(?m)^$number\. ") { return "$file has no $number under '$rest'" } }
        }
    }
    return ''
}
foreach ($entry in @($data.rules)) {
    $problem = Get-StatedProblem "$($entry.stated)"
    if ($problem) { $problems.Add("The rule '$($entry.id)' is stated where nothing is: $problem.") }
}

# ---- the values, and the layers each rule writes ----
function Test-InRepository([string]$Path) {
    return "$Path".Trim() -ne '' -and (Test-Path -LiteralPath (Join-Path $root ("$Path" -replace '/', '\')))
}
# A layer written in the file: a list of paths from the repository's top, each of which exists, or one text
# "none: <why or what is missing>". The first thing wrong, or nothing.
function Get-LayerProblem([string]$RuleId, [string]$LayerName, $Layer) {
    if ($null -eq $Layer) { return "The rule '$RuleId' has no layer '$LayerName': name its paths, or write ""none: <why or what is missing>""." }
    if ($Layer -is [string]) {
        if ($Layer -notmatch '^none: \S') { return "The rule '$RuleId' writes its layer '$LayerName' as '$Layer': a list of paths, or ""none: <why or what is missing>""." }
        return ''
    }
    if (@($Layer).Count -eq 0) { return "The rule '$RuleId' has an empty layer '$LayerName': name its paths, or write ""none: <why or what is missing>""." }
    foreach ($path in @($Layer)) {
        if (-not (Test-InRepository "$path")) { return "The rule '$RuleId' names '$path' in its layer '$LayerName', which is not in the repository." }
    }
    return ''
}
$valueIds = @{}
foreach ($one in @($data.values)) {
    foreach ($field in 'id', 'statement', 'principle') {
        if (-not "$($one.$field)".Trim()) { $problems.Add("A value has no $field (its id: '$($one.id)').") }
    }
    if ($valueIds.ContainsKey("$($one.id)")) { $problems.Add("The value '$($one.id)' is written twice.") }
    $valueIds["$($one.id)"] = $true
    if (@($one.documents).Count -eq 0) { $problems.Add("The value '$($one.id)' names no document of its principle.") }
    foreach ($path in @($one.documents)) {
        if (-not (Test-InRepository "$path")) { $problems.Add("The value '$($one.id)' names the document '$path', which is not in the repository.") }
    }
    if (@(@($data.rules) | Where-Object { "$($_.value)" -eq "$($one.id)" }).Count -eq 0) { $problems.Add("The value '$($one.id)' has no rule under it.") }
}
if ($valueIds.Count -eq 0) { $problems.Add('docs\axKit\rules.json has no values: the rules stand under a closed list of values.') }
foreach ($entry in @($data.rules)) {
    if (-not $valueIds.ContainsKey("$($entry.value)")) { $problems.Add("The rule '$($entry.id)' names the value '$($entry.value)', which is not one of the file's values.") }
    foreach ($layerName in 'tables', 'code') {
        $problem = Get-LayerProblem "$($entry.id)" $layerName $entry.layers.$layerName
        if ($problem) { $problems.Add($problem) }
    }
}

# ---- what holds each rule in release 6 ----
$contractIds = @(@($data.contracts) | ForEach-Object { "$($_.id)" })
$enforcerIds = @(@($data.enforcers) | ForEach-Object { "$($_.id)" })
function Get-Unheld($Entry) { return @(@($Entry.release6.unheld) | Where-Object { $null -ne $_ }) }
function Test-UnheldNow($Entry) { return @(Get-Unheld $Entry | Where-Object { "$($_.when)" -like 'now*' }).Count -gt 0 }
foreach ($entry in @($data.rules)) {
    $label = "The rule '$($entry.id)'"
    $next6 = $entry.release6
    if ($null -eq $next6) { $problems.Add("$label has no release6: its contract tables, its next check and what enforces it."); continue }
    if ($next6.contract -is [string] -or $null -eq $next6.contract) {
        if ("$($next6.contract)" -notmatch '^none: \S') { $problems.Add("$label names no contract table of release 6 and no reason: ""none: <why no table can hold it>"".") }
    }
    else {
        $held = @($next6.contract.PSObject.Properties)
        if ($held.Count -eq 0) { $problems.Add("$label names no contract table of release 6 and no reason: ""none: <why no table can hold it>"".") }
        foreach ($one in $held) {
            if ($contractIds -notcontains $one.Name) { $problems.Add("$label names the contract table '$($one.Name)', which is not one of the file's contracts.") }
            if (-not "$($one.Value)".Trim()) { $problems.Add("$label does not say what of it stands in the contract table '$($one.Name)'.") }
        }
    }
    if ($next6.next -is [string] -or $null -eq $next6.next) {
        if ("$($next6.next)" -notmatch '^(stays|none): \S') { $problems.Add("$label names no next check: each with its step, or ""stays: <which and why>"", or ""none: <why>"".") }
    }
    else {
        if (@($next6.next).Count -eq 0) { $problems.Add("$label names no next check: each with its step, or ""stays: <which and why>"", or ""none: <why>"".") }
        foreach ($one in @($next6.next)) {
            if ("$($one.step)" -notmatch '^[1-7]$' -or -not "$($one.check)".Trim()) { $problems.Add("$label has a next check without its words or its step of plan.md, 1 to 7 ('$($one.check)').") }
        }
    }
    if (@($next6.enforced).Count -eq 0 -or $null -eq $next6.enforced) { $problems.Add("$label does not say what enforces it.") }
    foreach ($one in @($next6.enforced)) {
        if ($null -ne $one -and $enforcerIds -notcontains "$one") { $problems.Add("$label is enforced by '$one', which is not one of the file's enforcers.") }
    }
    foreach ($one in @(Get-Unheld $entry)) {
        if ("$($one.when)" -notmatch '^(now( to step [1-7])?|from step [1-7] to step [1-7])$' -or -not "$($one.what)".Trim() -or -not "$($one.item)".Trim()) { $problems.Add("$label has an unheld part without its when (now, now to step 5, from step 3 to step 4), its what or its item ('$($one.when)').") }
    }
    if ((@($next6.enforced) -join ' ') -eq 'care' -and -not (Test-UnheldNow $entry)) { $problems.Add("$label is enforced by care alone and does not say it is unheld now: care is never a holder.") }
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
foreach ($entry in @($data.rules)) { $byRule["$($entry.id)"] = New-Object System.Collections.Generic.List[object] }
foreach ($one in $holders) { $byRule[$one.Id].Add($one) }
foreach ($entry in @($data.rules)) {
    if (@($byRule["$($entry.id)"] | Where-Object { -not $_.Care }).Count -eq 0 -and -not (Test-UnheldNow $entry)) { $problems.Add("The rule '$($entry.id)' has no holder: name the check that holds it, or say in its release6 that it is unheld now, with its open item (care is never a holder).") }
}

# The layers that come from the holders: the checks (the test classes) and the tooling (every other holder but care).
# Either says "none: <why>" in the file when nothing is in it, and only then.
$toolingKinds = @('hook', 'script', 'guard', 'file', 'github')
function Get-Layered([string]$RuleId, [string]$LayerName) {
    $kinds = if ($LayerName -eq 'checks') { @('test') } else { $toolingKinds }
    return @($byRule[$RuleId] | Where-Object { $kinds -contains $_.Kind })
}
foreach ($entry in @($data.rules)) {
    foreach ($layerName in 'checks', 'tooling') {
        $count = @(Get-Layered "$($entry.id)" $layerName).Count
        $written = $entry.layers.$layerName
        if ($count -eq 0 -and "$written" -notmatch '^none: \S') { $problems.Add("The rule '$($entry.id)' has nothing in its layer '$layerName': write in its layers ""$($layerName)"": ""none: <why or what is missing>"".") }
        if ($count -gt 0 -and $null -ne $written) { $problems.Add("The rule '$($entry.id)' writes its layer '$layerName' in the file, and $count holder(s) give it: take the line out of its layers.") }
    }
}
$gapCount = @(@($data.rules) | Where-Object { $e = $_; @('tables', 'checks', 'tooling', 'code' | Where-Object { $e.layers.$_ -is [string] }).Count -gt 0 }).Count

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host $_ }
    Write-Host "docs\axKit\rules.json does not hold: $($problems.Count) thing(s) to correct."
    exit 1
}

if ($List) {
    foreach ($line in @(Sort-Ordinal @($holders | ForEach-Object { "$($_.Id)`t$($_.Kind)`t$($_.Named)" } | Select-Object -Unique))) { $line }
    exit 0
}

# The points of the details ("1. ... 2. ...") that name no check: a point names one by a test class of tests, a script
# of the repository or a row of the guard. What a point says of release 6 is among them, since nothing holds it yet.
$testClasses = @{}
foreach ($file in $testFiles) { $testClasses[[IO.Path]::GetFileNameWithoutExtension($file.Name)] = $true }
function Test-NamesCheck([string]$Point) {
    foreach ($word in [regex]::Matches($Point, '\b[A-Z]\w*Tests\b')) { if ($testClasses.ContainsKey($word.Value)) { return $true } }
    foreach ($word in [regex]::Matches($Point, '\b(tools[\\/])?[\w-]+\.ps1\b')) { if (Test-Path -LiteralPath (Join-Path $root ($word.Value -replace '/', '\'))) { return $true } }
    foreach ($word in [regex]::Matches($Point, '\bG\d+\b')) { if ($guardRows -contains $word.Value) { return $true } }
    return $false
}
$loosePoints = @(foreach ($entry in @($data.rules | Where-Object { $_.details })) {
    $number = 0
    foreach ($point in @("$($entry.details)" -split '(?:^|(?<=[.)"]) )(?=\d+\. )' | Where-Object { $_ })) {
        $number++
        if (-not (Test-NamesCheck $point)) { [pscustomobject]@{ Id = "$($entry.id)"; Number = $number } }
    }
})
$pointWords = "$($loosePoints.Count) point(s) of the details name no check"

$alone = @(@($data.rules) | Where-Object { @($byRule["$($_.id)"] | Where-Object { -not $_.Care }).Count -eq 1 })
$careOnly = @(@($data.rules) | Where-Object { @($byRule["$($_.id)"] | Where-Object { -not $_.Care }).Count -eq 0 })
$unheldNow = @(@($data.rules) | Where-Object { Test-UnheldNow $_ })
$unheldLater = @(@($data.rules) | Where-Object { @(Get-Unheld $_ | Where-Object { "$($_.when)" -like 'from*' }).Count -gt 0 })
if ($Check) {
    $others = @($holders | Where-Object { $_.Sort -gt 0 }).Count
    Write-Host "docs/axKit/rules.json holds: $(@($data.rules).Count) rules, held by $testCount test classes and $others other checks; $($alone.Count) held by one check alone, $($careOnly.Count) by care alone or by nothing; $($unheldNow.Count) unheld now, whole or in part, $($unheldLater.Count) during the rebuild; under $($valueIds.Count) values, $gapCount rule(s) with a layer of none; $pointWords (-Gaps)."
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

if ($Value -ne '' -and -not $valueIds.ContainsKey($Value)) {
    "No value '$Value'. The values: $(@($data.values | ForEach-Object { $_.id }) -join ', ')."
    exit 1
}
$shownValues = @(@($data.values) | Where-Object { $Value -eq '' -or $_.id -eq $Value })
function Get-RulesOf($One) { return @(@($data.rules) | Where-Object { "$($_.value)" -eq "$($One.id)" }) }
function Format-Layer($Layer) { if ($Layer -is [string]) { return $Layer } return (@($Layer) -join ', ') }
function Format-Unheld($One) { return "$($One.when): $($One.what). Item: $($One.item)" }

# ---- the gaps: every layer written as none ----
if ($Gaps) {
    '# The layers of the rules that have nothing'
    ''
    $counts = [ordered]@{ tables = 0; checks = 0; tooling = 0; code = 0 }
    $withGap = 0
    foreach ($one in $shownValues) {
        foreach ($entry in @(Get-RulesOf $one)) {
            $missing = @('tables', 'checks', 'tooling', 'code' | Where-Object { $entry.layers.$_ -is [string] })
            if ($missing.Count -gt 0) { $withGap++ }
            foreach ($layerName in $missing) {
                $counts[$layerName]++
                "- $($entry.id) ($($one.id)), $($layerName): $($entry.layers.$layerName)"
            }
        }
    }
    if ($withGap -eq 0) { 'None.' }
    ''
    "$withGap rule(s) with a layer of none: tables $($counts.tables), checks $($counts.checks), tooling $($counts.tooling), code $($counts.code)."
    ''
    "## $pointWords"
    ''
    foreach ($one in @($shownValues | ForEach-Object { Get-RulesOf $_ })) {
        $numbers = @($loosePoints | Where-Object { $_.Id -ceq "$($one.id)" } | ForEach-Object { $_.Number })
        if ($numbers.Count -gt 0) { "- $($one.id): $($numbers -join ', ')" }
    }
    $shown = @($shownValues | ForEach-Object { Get-RulesOf $_ })
    $parts = @(
        @{ Title = 'Release 6: no table can hold it, and why'; Lines = @($shown | Where-Object { $_.release6.contract -is [string] } | ForEach-Object { "- $($_.id): $($_.release6.contract)" }) }
        @{ Title = 'Release 6: no next check'; Lines = @($shown | Where-Object { "$($_.release6.next)" -like 'none: *' } | ForEach-Object { "- $($_.id): $($_.release6.next)" }) }
        @{ Title = 'Release 6: enforced by care alone'; Lines = @($shown | Where-Object { (@($_.release6.enforced) -join ' ') -eq 'care' } | ForEach-Object { "- $($_.id)" }) }
        @{ Title = 'Unheld now, whole or in part'; Lines = @($shown | ForEach-Object { $id = $_.id; Get-Unheld $_ | Where-Object { "$($_.when)" -like 'now*' } | ForEach-Object { "- $id, $(Format-Unheld $_)" } }) }
        @{ Title = 'Unheld during the rebuild'; Lines = @($shown | ForEach-Object { $id = $_.id; Get-Unheld $_ | Where-Object { "$($_.when)" -like 'from*' } | ForEach-Object { "- $id, $(Format-Unheld $_)" } }) }
    )
    foreach ($part in $parts) {
        ''
        "## $($part.Title)"
        ''
        if ($part.Lines.Count -eq 0) { 'None.' } else { $part.Lines }
    }
    exit 0
}

# One rule with its five layers, then what holds it in release 6.
function Write-Rule($Entry) {
    $ofRule = @(Get-Ordered $byRule["$($Entry.id)"])
    $checks = @($ofRule | Where-Object { $_.Kind -eq 'test' })
    $tooling = @($ofRule | Where-Object { $toolingKinds -contains $_.Kind })
    $care = @($ofRule | Where-Object { $_.Care })
    ''
    "### $($Entry.id) (held by $($ofRule.Count))"
    ''
    "$($Entry.rule)"
    ''
    if ($Entry.details) { "Details: $($Entry.details)"; '' }
    "Decisions: $(@($Entry.decisions) -join ', ')"
    "1. Principle: $($Entry.stated)"
    "2. Tables: $(Format-Layer $Entry.layers.tables)"
    if ($checks.Count -eq 0) { "3. Checks: $($Entry.layers.checks)" }
    else { "3. Checks ($($checks.Count)):"; $checks | ForEach-Object { '   ' + (Format-Holder $_) } }
    if ($tooling.Count -eq 0) { "4. Tooling: $($Entry.layers.tooling)" }
    else { "4. Tooling ($($tooling.Count)):"; $tooling | ForEach-Object { '   ' + (Format-Holder $_) } }
    $care | ForEach-Object { '   ' + (Format-Holder $_) }
    "5. Code: $(Format-Layer $Entry.layers.code)"
    ''
    'In release 6:'
    if ($Entry.release6.contract -is [string]) { "- Table: $($Entry.release6.contract)" }
    else { $Entry.release6.contract.PSObject.Properties | ForEach-Object { "- Table $($_.Name): $($_.Value)" } }
    if ($Entry.release6.next -is [string]) { "- Next check: $($Entry.release6.next)" }
    else { @($Entry.release6.next) | ForEach-Object { "- Next check, step $($_.step): $($_.check)" } }
    "- Enforced by: $(@($Entry.release6.enforced) -join ', ')"
    Get-Unheld $Entry | ForEach-Object { "- Unheld $(Format-Unheld $_)" }
}

# ---- the page ----
'# The rules of axKit, under the values they serve'
''
'Each value, then each rule under it with its five layers: 1 principle, 2 tables, 3 checks, 4 tooling, 5 code. Then what holds it in release 6. docs\axKit\rules.json says the form; -Gaps lists the layers that have nothing and what is unheld.'
if ($Value -eq '' -and $Kind -eq '' -and $Rule -eq '') {
    ''
    '## The values'
    ''
    foreach ($one in $shownValues) {
        $ofValue = @(Get-RulesOf $one)
        "- $($one.id): $($one.statement) Rules: $(@($ofValue | ForEach-Object { $_.id }) -join ', ')."
    }
}
foreach ($one in $shownValues) {
    $ofValue = @(Get-RulesOf $one | Where-Object { ($Kind -eq '' -or $_.kind -eq $Kind) -and ($Rule -eq '' -or $_.id -eq $Rule) })
    if ($ofValue.Count -eq 0) { continue }
    ''
    "## Value: $($one.id)"
    ''
    "$($one.statement) Principle: $($one.principle)."
    foreach ($entry in $ofValue) { Write-Rule $entry }
}
if ($Rule -eq '' -and $Kind -eq '' -and $Value -eq '') {
    ''
    '## Held by one check alone: that check is never pruned'
    ''
    if ($alone.Count -eq 0) { 'None.' }
    foreach ($entry in $alone) { "- $($entry.id): $(@($byRule["$($entry.id)"] | Where-Object { -not $_.Care })[0].Name)" }
    ''
    '## Held by care alone, or by nothing: candidates for a check'
    ''
    if ($careOnly.Count -eq 0) { 'None.' }
    foreach ($entry in $careOnly) { "- $($entry.id): $($entry.rule)" }
}
exit 0
