<#
.SYNOPSIS
Walks the chain from a decision to its rule, its practice and its check by ids alone, and lists every gap, one a line;
or checks that no id is broken and that the gaps have not grown (-Check).

.DESCRIPTION
The chain: a decision (spec\decisions.json), the rule that says it (docs\axKit\rules.json and docs\axKit\security.json,
the member decisions of each rule), the practice that carries the rule out (docs\axKit\process.json, the member serves
of each step), and the check that fails when it is not done (the member check of a step, the others of a rule, the
test classes with their Trait "Holds", the heldBy of a security rule). Nothing is written; each file is read once.

A broken id is a fault of the files: a decision, a rule, a role or a check that is named and does not exist, or a rule
without the member decisions. A gap is a link that is not there. The kinds of gap:

  decision        an approved decision that no place holds (held is no)
  link            an approved decision at home in a rule, a security rule or the procedure that no rule names; or a
                  decision whose link names a rule that does not name it back
  rule            a rule that names no decision or a replaced one, that no practice serves and no test class holds, or
                  that is unheld now in a part (its release6)
  security-rule   a security rule that names no decision or a replaced one, that nothing holds, or whose check sees
                  only a part
  practice        a step with a part that no check holds (its "unheld:"), or with a check that holds none of the rules
                  the step serves

A decision held in part is counted in the last lines and is no gap, since its row says which part. Test classes that
name no rule are counted there too: a test of an app's behaviour needs none.

-Check, one of the quick checks (tools\pages.ps1), ends with 1 on a broken id, and when a kind has more gaps than the
number docs\axKit\process.json keeps for it in "gaps". With fewer it says to lower the number, and passes. A new gap is
closed, or the number is raised in the commit that says why.

The script stays ASCII.

.EXAMPLE
  .\tools\chain.ps1                     every gap, and the count
  .\tools\chain.ps1 -Kind practice      the gaps of one kind
  .\tools\chain.ps1 -Rule git           one rule (or SR-12) with its decisions, practices, checks and gaps
  .\tools\chain.ps1 -Decision D-760     from one decision to its rules, their practices and their checks
  .\tools\chain.ps1 -Check              no broken id, no more gaps than are kept

.ROLE
  Group: find
  For: builder, coordinator
  Example: .\tools\chain.ps1 -Rule git
#>
[CmdletBinding()]
param([string]$Rule = '', [string]$Decision = '', [string]$Kind = '', [switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $PSScriptRoot 'ordinal.ps1')
$kinds = @('decision', 'link', 'rule', 'security-rule', 'practice')

function Read-Table([string]$Path) {
    return [IO.File]::ReadAllText((Join-Path $root $Path), [Text.Encoding]::UTF8) | ConvertFrom-Json
}
$process = Read-Table 'docs\axKit\process.json'
$ruleBook = Read-Table 'docs\axKit\rules.json'
$bundleRules = @($ruleBook.rules)
# The values above the rules (stability). One may hold a decision, and it names none back: its rules do.
$values = @($ruleBook.values | ForEach-Object { "$($_.id)" })
$securityRules = @((Read-Table 'docs\axKit\security.json').rules)
$register = @((Read-Table 'spec\decisions.json').decisions)
$roles = @((Read-Table 'docs\axKit\roles.json').actors | ForEach-Object { "$($_.id)" })
$guardRows = @((Read-Table 'tools\hooks\claude-guard.json').rows | ForEach-Object { "$($_.id)" })

if ($Kind -and $kinds -cnotcontains $Kind) { Write-Host "No kind of gap is called '$Kind': $($kinds -join ', ')."; exit 2 }

# ---- what each id is ----
$decisions = @{}
foreach ($row in $register) { $decisions["$($row.id)"] = $row }
$steps = @($process.moments | ForEach-Object { @($_.steps) })
# Every rule of both files: its id, which kind of gap it has, its entry and the decisions it names.
$rules = [ordered]@{}
foreach ($entry in $bundleRules) { $rules["$($entry.id)"] = [pscustomobject]@{ Id = "$($entry.id)"; Of = 'rule'; Entry = $entry } }
foreach ($entry in $securityRules) { $rules["$($entry.id)"] = [pscustomobject]@{ Id = "$($entry.id)"; Of = 'security-rule'; Entry = $entry } }

# What holds each rule of rules.json: the holders named under it, and the test classes that say so themselves.
$holders = @{}
$known = @{}
foreach ($row in $guardRows) { $known[$row] = $true }
foreach ($entry in $bundleRules) {
    $holders["$($entry.id)"] = New-Object System.Collections.Generic.List[string]
    foreach ($other in @($entry.others | Where-Object { $null -ne $_ -and "$($_.kind)" -ne 'care' })) {
        $holders["$($entry.id)"].Add("$($other.name)")
        $known["$($other.name)"] = $true
    }
}
$testsOf = @{}
$silentTests = 0
$testFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'tests') -Directory | Where-Object { $_.Name -like '*.Tests' } |
    ForEach-Object { [IO.Directory]::GetFiles($_.FullName, '*.cs', [IO.SearchOption]::AllDirectories) } |
    Where-Object { $_ -notmatch '\\(bin|obj|Shared)\\' })
foreach ($file in @(Sort-Ordinal $testFiles)) {
    $text = [IO.File]::ReadAllText($file)
    $name = "$(($file.Substring($root.Length + 1) -split '\\')[1])/$([IO.Path]::GetFileNameWithoutExtension($file))"
    $held = @([regex]::Matches($text, '\[Trait\("Holds",\s*"([^"]+)"\)\]') | ForEach-Object { $_.Groups[1].Value })
    if (-not $text.Contains('[Fact') -and -not $text.Contains('[Theory')) { continue }
    if ($held.Count -eq 0 -and -not $known.ContainsKey($name)) { $silentTests++ }
    $known[$name] = $true
    foreach ($id in $held) {
        if (-not $testsOf.ContainsKey($id)) { $testsOf[$id] = New-Object System.Collections.Generic.List[string] }
        $testsOf[$id].Add($name)
    }
}

# ---- the findings ----
$broken = New-Object System.Collections.Generic.List[string]
$gaps = New-Object System.Collections.Generic.List[object]
function Add-Gap([string]$Of, [string]$Id, [string]$Said) { $gaps.Add([pscustomobject]@{ Of = $Of; Id = $Id; Line = "$Of ${Id}: $Said" }) }

# The ids of a rule's decisions; none when it says "none: <why>".
function Get-Named($Entry) { if ($Entry.decisions -is [string]) { return @() } return @($Entry.decisions | Where-Object { $null -ne $_ } | ForEach-Object { "$_" }) }
function Get-Holder([string]$Said) { return ($Said -split ':\s', 2)[0].Trim() }

$namedBy = @{}
foreach ($one in $rules.Values) {
    $written = $one.Entry.decisions
    if ($null -eq $written -or ($written -is [string] -and $written -notmatch '^none: \S') -or ($written -isnot [string] -and @($written).Count -eq 0)) {
        $broken.Add("$($one.Of) $($one.Id): has no member decisions, a list of ids or ""none: <why>""")
        continue
    }
    if ($written -is [string]) { Add-Gap $one.Of $one.Id "names no decision ($($written.Substring(6)))"; continue }
    foreach ($id in Get-Named $one.Entry) {
        if (-not $decisions.ContainsKey($id)) { $broken.Add("$($one.Of) $($one.Id): names $id, which is no decision of spec/decisions.json"); continue }
        if (-not $namedBy.ContainsKey($id)) { $namedBy[$id] = New-Object System.Collections.Generic.List[string] }
        $namedBy[$id].Add($one.Id)
        $row = $decisions[$id]
        if ("$($row.state)" -eq 'replaced') { Add-Gap $one.Of $one.Id "names $id, which $($row.replacedBy) replaced" }
        elseif ("$($row.state)" -ne 'approved') { Add-Gap $one.Of $one.Id "names $id, which is not approved" }
    }
}

$servedBy = @{}
foreach ($step in $steps) {
    $id = "$($step.id)"
    $served = @($step.serves | ForEach-Object { "$_" })
    if ($served.Count -eq 0) { $broken.Add("practice ${id}: serves no rule") }
    foreach ($ruleId in $served) {
        if (-not $rules.Contains($ruleId)) { $broken.Add("practice ${id}: serves $ruleId, which is no rule"); continue }
        if (-not $servedBy.ContainsKey($ruleId)) { $servedBy[$ruleId] = New-Object System.Collections.Generic.List[string] }
        $servedBy[$ruleId].Add($id)
    }
    foreach ($role in @($step.who)) { if ($roles -cnotcontains "$role") { $broken.Add("practice ${id}: names the role $role, which docs/axKit/roles.json does not have") } }
    if (@($step.check).Count -eq 0) { $broken.Add("practice ${id}: has no member check, a holder or ""unheld: <what>""") }
    foreach ($said in @($step.check)) {
        $holder = Get-Holder "$said"
        if ($holder -ceq 'unheld') { Add-Gap 'practice' $id "$said"; continue }
        if (-not $known.ContainsKey($holder)) { $broken.Add("practice ${id}: names the check $holder, which is no test class, no row of the guard and no holder in docs/axKit/rules.json"); continue }
        $holds = @($served | Where-Object { ($holders.ContainsKey($_) -and $holders[$_].Contains($holder)) -or ($testsOf.ContainsKey($_) -and $testsOf[$_].Contains($holder)) })
        if ($holds.Count -eq 0) { Add-Gap 'practice' $id "its check $holder holds none of the rules it serves ($($served -join ', '))" }
    }
}

foreach ($entry in $bundleRules) {
    $id = "$($entry.id)"
    if (-not $servedBy.ContainsKey($id) -and -not $testsOf.ContainsKey($id)) { Add-Gap 'rule' $id 'no practice serves it and no test class holds it' }
    foreach ($part in @($entry.release6.unheld | Where-Object { $null -ne $_ -and "$($_.when)" -like 'now*' })) { Add-Gap 'rule' $id "unheld $($part.when): $($part.what). Item: $($part.item)" }
}
foreach ($entry in $securityRules) {
    if (@($entry.heldBy | Where-Object { "$_".Trim() }).Count -eq 0) { Add-Gap 'security-rule' "$($entry.id)" 'nothing holds it' }
    if ("$($entry.checkSees)".Trim()) { Add-Gap 'security-rule' "$($entry.id)" "its check sees a part: $($entry.checkSees)" }
}

$inPart = 0
foreach ($row in $register) {
    if ("$($row.state)" -ne 'approved') { continue }
    $id = "$($row.id)"
    $place = "$($row.home)"
    if ($place -ne 'none' -and "$($row.held)" -eq 'no') { Add-Gap 'decision' $id "approved, and no place holds it ($($row.topic); home: $place)" }
    if ("$($row.held)" -eq 'part') { $inPart++ }
    $ofAValue = @($row.link | Where-Object { "$_" -like 'rules.json:*' -and $values -ccontains ("$_" -split ':', 2)[1] }).Count -gt 0
    if (@('rule', 'security-rule', 'procedure') -ccontains $place -and -not $ofAValue -and -not $namedBy.ContainsKey($id)) { Add-Gap 'link' $id "approved, its home is a $place, and no rule names it ($($row.topic))" }
    foreach ($to in @($row.link | Where-Object { "$_" -match '^(rules|security)\.json:' })) {
        $ruleId = ("$to" -split ':', 2)[1]
        if ("$to" -like 'rules.json:*' -and $values -ccontains $ruleId) { continue }
        if (-not $rules.Contains($ruleId)) { $broken.Add("decision ${id}: its link names $ruleId, which is no rule") }
        elseif (-not $namedBy.ContainsKey($id) -or -not $namedBy[$id].Contains($ruleId)) { Add-Gap 'link' $id "its link names $ruleId, which does not name it back" }
    }
}

# ---- the quick check ----
if ($Check) {
    $faults = New-Object System.Collections.Generic.List[string]
    foreach ($line in $broken) { $faults.Add($line) }
    foreach ($of in $kinds) {
        $count = @($gaps | Where-Object { $_.Of -ceq $of }).Count
        $kept = $process.gaps.$of
        if ($null -eq $kept) { $faults.Add("gaps of the kind ${of}: $count, and docs/axKit/process.json keeps no number for it in ""gaps""") }
        elseif ($count -gt [int]$kept) { $faults.Add("gaps of the kind ${of}: $count, and $kept are kept: close the new one (tools\chain.ps1 -Kind $of), or raise the number in ""gaps"" of docs/axKit/process.json and say why") }
        elseif ($count -lt [int]$kept) { Write-Host "gaps of the kind ${of}: $count, and $kept are kept: lower the number in ""gaps"" of docs/axKit/process.json to $count" }
    }
    $faults | ForEach-Object { Write-Host $_ }
    if ($faults.Count -gt 0) { Write-Host "The chain does not hold: $($faults.Count) thing(s) to correct."; exit 1 }
    Write-Host "The chain holds: $($decisions.Count) decisions, $($rules.Count) rules, $($steps.Count) practices, no broken id, $($gaps.Count) gaps, no more than are kept."
    exit 0
}

# ---- one chain ----
function Write-Rule($One) {
    $id = $One.Id
    $said = if ($One.Entry.decisions -is [string]) { @("$($One.Entry.decisions)") } else {
        @(Get-Named $One.Entry | ForEach-Object { if ($decisions.ContainsKey($_)) { "$_ $($decisions[$_].topic), $($decisions[$_].state)" } else { "$_, which does not exist" } })
    }
    "$($One.Of) ${id}: $($One.Entry.rule)"
    $said | ForEach-Object { "decision: $_" }
    if ($One.Of -eq 'security-rule') {
        "under the rule: $($One.Entry.under)"
        @($One.Entry.heldBy | Where-Object { "$_".Trim() }) | ForEach-Object { "check: $_" }
    }
    if ($servedBy.ContainsKey($id)) { "practices: $($servedBy[$id] -join ', ')" } elseif ($One.Of -eq 'rule') { 'practices: none' }
    if ($One.Of -eq 'rule') {
        @($holders[$id]) | ForEach-Object { "check: $_" }
        if ($testsOf.ContainsKey($id)) { @($testsOf[$id]) | ForEach-Object { "check: $_" } }
    }
}
function Write-Count([object[]]$Shown) {
    foreach ($one in $Shown) { $one.Line }
    if ($Shown.Count -eq 0) { 'chain: whole' } else { "chain: $($Shown.Count) gaps" }
}

if ($Rule) {
    if (-not $rules.Contains($Rule)) { Write-Host "No rule of docs/axKit/rules.json or docs/axKit/security.json is called '$Rule'."; exit 2 }
    Write-Rule $rules[$Rule]
    Write-Count @($gaps | Where-Object { $_.Id -ceq $rules[$Rule].Id -and $_.Of -ceq $rules[$Rule].Of })
    exit 0
}
if ($Decision) {
    if (-not $decisions.ContainsKey($Decision)) { Write-Host "No decision of spec/decisions.json is called '$Decision'."; exit 2 }
    $row = $decisions[$Decision]
    $id = "$($row.id)"
    "decision $id ($($row.topic)), $($row.state), home: $($row.home), held: $($row.held)"
    if ($namedBy.ContainsKey($id)) { foreach ($ruleId in $namedBy[$id]) { Write-Rule $rules[$ruleId] } } else { 'rules: none names it' }
    Write-Count @($gaps | Where-Object { $_.Id -ceq $id })
    exit 0
}

# ---- every gap ----
foreach ($line in $broken) { "broken: $line" }
$shownKinds = if ($Kind) { @($Kind) } else { $kinds }
$shownGaps = @($shownKinds | ForEach-Object { $of = $_; $gaps | Where-Object { $_.Of -ceq $of } })
foreach ($one in $shownGaps) { $one.Line }
foreach ($of in $shownKinds) { "gaps of the kind ${of}: $(@($gaps | Where-Object { $_.Of -ceq $of }).Count)" }
if (-not $Kind) {
    "decisions held in part: $inPart"
    "test classes that name no rule: $silentTests"
}
if ($broken.Count -gt 0) { "broken ids: $($broken.Count)" }
if ($shownGaps.Count -eq 0) { 'chain: whole' } else { "chain: $($shownGaps.Count) gaps" }
exit 0
