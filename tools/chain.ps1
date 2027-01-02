<#
.SYNOPSIS
Walks the chain from a decision to its rule, its practice and its check by ids alone, and lists every gap, one a line;
or checks that no id is broken and that every gap is one of those that wait by name (-Check).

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
  rule            a rule that names no decision or a replaced one, or that no practice serves and no test class holds
  security-rule   a security rule that names no decision or a replaced one, that nothing holds, or whose check sees
                  only a part
  practice        a step with a part that no check holds (its "unheld:"), or with a check that holds none of the rules
                  the step serves
  unheld          a part of a rule that nothing holds, now or during the rebuild (its release6)

A decision held in part is counted in the last lines and is no gap, since its row says which part. Test classes that
name no rule are counted there too: a test of an app's behaviour needs none.

The gaps that are known stand by name in tools\Core\gaps.json: groups of one kind, one reason and one item, one name a
line, each name whole. No number of them is written there; the counts printed are those of the list. Two kinds of it are
not found here: "finding" is written by hand, what an audit found and no script can see, and one that goes stands in the
file's list "left" with its reason; "place" is the decisions whose words of their place lead nowhere yet, which
tools\decisions.ps1 -Check holds.

-Check, one of the quick checks (tools\pages.ps1), ends with 1
  - on a broken id;
  - on a gap the list does not name (close it, or name it there with a reason of its own and its item), and on a name
    that is no gap any more, so that the list shrinks in the same commit;
  - on two gaps of one name;
  - against the commits it compares with, HEAD and the one HEAD shares with origin/main: on a new name under a reason
    that stood there before; on a finding that is gone and not in "left"; on a decision that was held by nothing and is no
    gap now, unless it was replaced, or is held and its link or the words of its place are new; and on an unheld part that
    left rules.json, unless a check that is new since then names that part, its words as they stood (under "what" of the
    rule's holder, or in the file of the test class), or it was said again: the same words at another time, or under the
    same item with at least half of its longer words.
What it could not compare, as on GitHub, which has the pushed commit alone, it says in a line of its own.
-Mend takes the names that are no gap any more out of the list, and writes nothing else.

The script stays ASCII.

.EXAMPLE
  .\tools\chain.ps1                     every gap, and the count
  .\tools\chain.ps1 -Kind practice      the gaps of one kind
  .\tools\chain.ps1 -Rule git           one rule (or SR-12) with its decisions, practices, checks and gaps
  .\tools\chain.ps1 -Decision D-760     from one decision to its rules, their practices and their checks
  .\tools\chain.ps1 -Check              no broken id, and every gap waits by name
  .\tools\chain.ps1 -Mend               the closed gaps taken out of the list of those that wait

.ROLE
  Group: find
  For: builder, coordinator
  Example: .\tools\chain.ps1 -Rule git
#>
[CmdletBinding()]
param([string]$Rule = '', [string]$Decision = '', [string]$Kind = '', [switch]$Check, [switch]$Mend)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $PSScriptRoot 'ordinal.ps1')
$kinds = @('decision', 'link', 'rule', 'security-rule', 'practice', 'unheld')
# The kinds that no walk of the chain finds: written by hand, and held by tools\decisions.ps1.
$notWalked = 'finding', 'place'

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
$fileOfTest = @{}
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
    $fileOfTest[$name] = $file
    foreach ($id in $held) {
        if (-not $testsOf.ContainsKey($id)) { $testsOf[$id] = New-Object System.Collections.Generic.List[string] }
        $testsOf[$id].Add($name)
    }
}

# ---- the findings ----
$broken = New-Object System.Collections.Generic.List[string]
$gaps = New-Object System.Collections.Generic.List[object]
# A gap: its kind, the id of what has it, which gap of that id it is (its name in the list of those that wait), its words.
function Add-Gap([string]$Of, [string]$Id, [string]$Which, [string]$Said) { $gaps.Add([pscustomobject]@{ Of = $Of; Id = $Id; Name = $(if ($Which) { "$Id, $Which" } else { $Id }); Line = "$Of ${Id}: $Said" }) }
function Get-UnheldName($Part) { return "$($Part.when): $($Part.what)" }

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
    if ($written -is [string]) { Add-Gap $one.Of $one.Id 'no decision' "names no decision ($($written.Substring(6)))"; continue }
    foreach ($id in Get-Named $one.Entry) {
        if (-not $decisions.ContainsKey($id)) { $broken.Add("$($one.Of) $($one.Id): names $id, which is no decision of spec/decisions.json"); continue }
        if (-not $namedBy.ContainsKey($id)) { $namedBy[$id] = New-Object System.Collections.Generic.List[string] }
        $namedBy[$id].Add($one.Id)
        $row = $decisions[$id]
        if ("$($row.state)" -eq 'replaced') { Add-Gap $one.Of $one.Id "$id replaced" "names $id, which $($row.replacedBy) replaced" }
        elseif ("$($row.state)" -ne 'approved') { Add-Gap $one.Of $one.Id "$id not approved" "names $id, which is not approved" }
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
        if ($holder -ceq 'unheld') { Add-Gap 'practice' $id "$said" "$said"; continue }
        if (-not $known.ContainsKey($holder)) { $broken.Add("practice ${id}: names the check $holder, which is no test class, no row of the guard and no holder in docs/axKit/rules.json"); continue }
        $holds = @($served | Where-Object { ($holders.ContainsKey($_) -and $holders[$_].Contains($holder)) -or ($testsOf.ContainsKey($_) -and $testsOf[$_].Contains($holder)) })
        if ($holds.Count -eq 0) { Add-Gap 'practice' $id $holder "its check $holder holds none of the rules it serves ($($served -join ', '))" }
    }
}

foreach ($entry in $bundleRules) {
    $id = "$($entry.id)"
    if (-not $servedBy.ContainsKey($id) -and -not $testsOf.ContainsKey($id)) { Add-Gap 'rule' $id 'neither served nor tested' 'no practice serves it and no test class holds it' }
    foreach ($part in @($entry.release6.unheld | Where-Object { $null -ne $_ })) { Add-Gap 'unheld' $id (Get-UnheldName $part) "$($part.when): $($part.what). Item: $($part.item)" }
}
foreach ($entry in $securityRules) {
    if (@($entry.heldBy | Where-Object { "$_".Trim() }).Count -eq 0) { Add-Gap 'security-rule' "$($entry.id)" 'held by nothing' 'nothing holds it' }
    if ("$($entry.checkSees)".Trim()) { Add-Gap 'security-rule' "$($entry.id)" "seen in part: $($entry.checkSees)" "its check sees a part: $($entry.checkSees)" }
}

$inPart = 0
foreach ($row in $register) {
    if ("$($row.state)" -ne 'approved') { continue }
    $id = "$($row.id)"
    $place = "$($row.home)"
    if ($place -ne 'none' -and "$($row.held)" -eq 'no') { Add-Gap 'decision' $id '' "approved, and no place holds it ($($row.topic); home: $place)" }
    if ("$($row.held)" -eq 'part') { $inPart++ }
    $ofAValue = @($row.link | Where-Object { "$_" -like 'rules.json:*' -and $values -ccontains ("$_" -split ':', 2)[1] }).Count -gt 0
    if (@('rule', 'security-rule', 'procedure') -ccontains $place -and -not $ofAValue -and -not $namedBy.ContainsKey($id)) { Add-Gap 'link' $id 'in no rule' "approved, its home is a $place, and no rule names it ($($row.topic))" }
    foreach ($to in @($row.link | Where-Object { "$_" -match '^(rules|security)\.json:' })) {
        $ruleId = ("$to" -split ':', 2)[1]
        if ("$to" -like 'rules.json:*' -and $values -ccontains $ruleId) { continue }
        if (-not $rules.Contains($ruleId)) { $broken.Add("decision ${id}: its link names $ruleId, which is no rule") }
        elseif (-not $namedBy.ContainsKey($id) -or -not $namedBy[$id].Contains($ruleId)) { Add-Gap 'link' $id $ruleId "its link names $ruleId, which does not name it back" }
    }
}

# ---- the gaps that wait by name ----
$listName = 'tools/Core/gaps.json'
$listPath = Join-Path $root 'tools\Core\gaps.json'
function Read-Groups([string]$Text) { return @(($Text | ConvertFrom-Json).gaps | Where-Object { $null -ne $_ }) }
# The findings that left the list, each an id and its reason.
function Read-Left([string]$Text) { return @(($Text | ConvertFrom-Json).left | Where-Object { $null -ne $_ }) }

# The list written again with the groups given: the member "gaps" alone, the last of the file. A file in another form is
# refused, and nothing is written.
function Save-Groups($Groups) {
    $quote = { param([string]$Said) '"' + $Said.Replace('\', '\\').Replace('"', '\"') + '"' }
    $written = @(foreach ($group in $Groups) {
        "    { ""kind"": $(& $quote $group.kind), ""item"": $(& $quote $group.item),`n      ""reason"": $(& $quote $group.reason),`n      ""ids"": [`n" +
        (@($group.ids | ForEach-Object { '        ' + (& $quote $_) }) -join ",`n") + "`n      ] }"
    })
    $text = [IO.File]::ReadAllText($listPath, [Text.Encoding]::UTF8)
    $list = [regex]::Match($text, '(?m)^  "gaps": \[\r?$')
    if (-not $list.Success -or $text.Substring($list.Index + $list.Length) -match '(?m)^  "') { Write-Host "$listName is not in the form this script writes (""gaps"" its last member, on a line of its own): nothing was taken out."; exit 1 }
    $start = $list.Index
    $new = '  "gaps": [' + "`n" + ($written -join ",`n") + "`n  ]`n}`n"
    if ($text.Contains("`r`n")) { $new = $new.Replace("`n", "`r`n") }
    [IO.File]::WriteAllText($listPath, $text.Substring(0, $start) + $new, (New-Object Text.UTF8Encoding($false)))
}

# The commits compared with, each once, and a file as it is at one; $null where git has none.
$shared = $false
function Get-ComparedCommits {
    return @(@(foreach ($asked in @(, @('rev-parse', '--verify', '--quiet', 'HEAD')) + @(, @('merge-base', 'HEAD', 'origin/main'))) {
        $said = Get-GitOutputBytes $root $asked
        if ($null -ne $said) { [Text.Encoding]::ASCII.GetString($said).Trim(); if ($asked[0] -ceq 'merge-base') { $script:shared = $true } }
    }) | Select-Object -Unique)
}
function Read-Committed([string]$Commit, [string]$Path) {
    $said = Get-GitOutputBytes $root @('show', "${Commit}:$Path")
    if ($null -eq $said) { return $null }
    return [Text.Encoding]::UTF8.GetString($said)
}

# Words as they are compared across files: one space between them, and no marks of a comment.
function Get-Plain([string]$Said) { return [regex]::Replace([regex]::Replace($Said, '(?m)^\s*(?:///?|#)', ' '), '\s+', ' ').Trim() }
# Whether one unheld part says again what another said: the same words, or the same item and half of the longer words.
function Test-SaidAgain($Was, $Now) {
    if ("$($Was.what)" -ceq "$($Now.what)") { return $true }
    if ("$($Was.item)" -cne "$($Now.item)") { return $false }
    $words = { param([string]$Said) @([regex]::Matches($Said.ToLowerInvariant(), '\w{4,}') | ForEach-Object { $_.Value } | Select-Object -Unique) }
    $old = @(& $words $Was.what)
    $new = @(& $words $Now.what)
    return $old.Count -gt 0 -and @($old | Where-Object { $new -ccontains $_ }).Count * 2 -ge $old.Count
}

# What a commit had and the files have no more, or have in a form they may not: a line each.
function Get-CommitFaults([string]$Commit, $Groups, $Left) {
    $at = $Commit.Substring(0, 8)
    # The decisions nothing held then.
    $wasRegister = Read-Committed $Commit 'spec/decisions.json'
    foreach ($was in @(if ($wasRegister) { ($wasRegister | ConvertFrom-Json).decisions | Where-Object { "$($_.state)" -ceq 'approved' -and "$($_.home)" -cne 'none' -and "$($_.held)" -ceq 'no' } })) {
        $id = "$($was.id)"
        $now = $decisions[$id]
        if ($null -eq $now -or "$($now.state)" -ceq 'replaced') { continue }
        if ("$($now.state)" -ceq 'approved' -and "$($now.home)" -cne 'none' -and "$($now.held)" -ceq 'no') { continue }
        $newLink = @($now.link | Where-Object { $_ -and @($was.link) -cnotcontains $_ }).Count -gt 0
        $newWords = "$($now.where)".Trim() -and "$($now.where)" -cne "$($was.where)"
        if (('yes', 'part') -ccontains "$($now.held)" -and "$($now.home)" -cne 'none' -and ($newLink -or $newWords)) { continue }
        "decision ${id}: nothing held it at $at, and it is no gap now (state: $($now.state); home: $($now.home); held: $($now.held)) while its link and the words of its place are those of then: say what holds it (tools\decisions.ps1 -Held or -Link), or put it back"
    }
    $wasRules = Read-Committed $Commit 'docs/axKit/rules.json'
    foreach ($was in @(if ($wasRules) { ($wasRules | ConvertFrom-Json).rules })) {
        $id = "$($was.id)"
        $now = @($bundleRules | Where-Object { "$($_.id)" -ceq $id })
        if ($now.Count -eq 0) { continue }
        $before = @($was.release6.unheld | Where-Object { $null -ne $_ })
        $after = @($now[0].release6.unheld | Where-Object { $null -ne $_ })
        $gone = @($before | Where-Object { $name = Get-UnheldName $_; @($after | Where-Object { (Get-UnheldName $_) -ceq $name }).Count -eq 0 })
        if ($gone.Count -eq 0) { continue }
        # A part said in other words: each new part takes the place of one old part at most.
        $fresh = New-Object System.Collections.Generic.List[object]
        foreach ($part in $after) { $name = Get-UnheldName $part; if (@($before | Where-Object { (Get-UnheldName $_) -ceq $name }).Count -eq 0) { $fresh.Add($part) } }
        $gone = @(foreach ($part in $gone) {
            $again = @($fresh | Where-Object { Test-SaidAgain $part $_ })
            if ($again.Count -gt 0) { [void]$fresh.Remove($again[0]) } else { $part }
        })
        if ($gone.Count -eq 0) { continue }
        # What the new holders say they hold: a holder of the rule under "what", a test class anywhere in its file.
        $othersThen = @($was.others | Where-Object { $null -ne $_ } | ForEach-Object { "$($_.name)" })
        $says = @($now[0].others | Where-Object { $null -ne $_ -and "$($_.kind)" -cne 'care' -and $othersThen -cnotcontains "$($_.name)" } | ForEach-Object { Get-Plain "$($_.what)" })
        $testsThen = @()
        $found = Get-GitOutputBytes $root @('grep', '-l', '-F', "[Trait(""Holds"", ""$id"")]", $Commit, '--', 'tests')
        if ($null -ne $found) { $testsThen = @([regex]::Matches([Text.Encoding]::UTF8.GetString($found), '(?m)^[^:]+:tests/([^/]+)/(?:.*/)?([^/]+)\.cs\r?$') | ForEach-Object { "$($_.Groups[1].Value)/$($_.Groups[2].Value)" }) }
        foreach ($test in @($testsOf[$id] | Where-Object { $_ -and $testsThen -cnotcontains $_ })) { $says += Get-Plain ([IO.File]::ReadAllText($fileOfTest[$test])) }
        foreach ($part in $gone) {
            $words = Get-Plain "$($part.what)"
            if (@($says | Where-Object { $_.Contains($words) }).Count -gt 0) { continue }
            "rule ${id}: what was unheld at $at is gone from docs/axKit/rules.json, and no check that is new since names it: let the check that holds it now say these words, or put it back: $(Get-UnheldName $part)"
        }
    }    $wasList = Read-Committed $Commit $listName
    $wasGroups = @(if ($wasList) { Read-Groups $wasList })
    if ($wasGroups.Count -eq 0) { return }
    $reasons = @($wasGroups | ForEach-Object { "$($_.reason)" })
    $wasNames = @{}
    foreach ($group in $wasGroups) { foreach ($id in $group.ids) { $wasNames["$($group.kind)`t$id"] = $true } }
    $stands = @($Groups | Where-Object { "$($_.kind)" -ceq 'finding' } | ForEach-Object { $_.ids }) + @($Left | ForEach-Object { "$($_.id)" })
    foreach ($id in @($wasGroups | Where-Object { "$($_.kind)" -ceq 'finding' } | ForEach-Object { $_.ids })) {
        if ($stands -cnotcontains $id) { "finding ${id}: waited at $at and is gone from ${listName}: put it back, or name it in ""left"" there with what mended it" }
    }
    foreach ($group in $Groups) {
        if ($reasons -cnotcontains "$($group.reason)") { continue }
        foreach ($id in $group.ids) { if (-not $wasNames["$($group.kind)`t$id"]) { "$($group.kind) ${id}: waits in $listName under a reason that was there at ${at}: give it a group with a reason of its own" } }
    }
}

# ---- the quick check ----
if ($Check -or $Mend) {
    $faults = New-Object System.Collections.Generic.List[string]
    foreach ($line in $broken) { $faults.Add($line) }
    $listText = [IO.File]::ReadAllText($listPath, [Text.Encoding]::UTF8)
    $groups = @(Read-Groups $listText)
    $leftFindings = @(Read-Left $listText)
    foreach ($one in $leftFindings) { if (-not "$($one.id)".Trim() -or -not "$($one.reason)".Trim()) { $faults.Add("$listName has an entry of ""left"" without its id or its reason") } }
    $open = @{}
    foreach ($gap in $gaps) {
        $name = "$($gap.Of)`t$($gap.Name)"
        if ($open.ContainsKey($name)) { $faults.Add("$($gap.Of) $($gap.Name): two gaps have this name: say each in words of its own") }
        $open[$name] = $gap
    }
    $waits = @{}
    $closed = @{}
    foreach ($group in $groups) {
        $of = "$($group.kind)"
        if (@($kinds + $notWalked) -cnotcontains $of) { $faults.Add("$listName has a group of gaps of the kind '$of': the kinds are $(@($kinds + $notWalked) -join ', ')") }
        if (-not "$($group.reason)".Trim() -or -not "$($group.item)".Trim()) { $faults.Add("$listName has a group of the kind $of without a reason or an item") }
        foreach ($id in $group.ids) {
            if ($waits["$of`t$id"]) { $faults.Add("$of ${id}: stands twice in $listName") }
            $waits["$of`t$id"] = $true
            if ($notWalked -cnotcontains $of -and -not $open.ContainsKey("$of`t$id")) { $closed["$of`t$id"] = $true }
        }
    }
    if ($Mend) {
        if ($faults.Count -gt 0) { $faults | ForEach-Object { Write-Host $_ }; Write-Host 'Nothing was taken out: mend these first.'; exit 1 }
        # A reader that sees nothing any more makes every gap look closed.
        foreach ($of in $kinds) {
            $gone = @($closed.Keys | Where-Object { $_.StartsWith("$of`t") }).Count
            if ($gone -gt 1 -and $gone * 3 -gt @($waits.Keys | Where-Object { $_.StartsWith("$of`t") }).Count) { Write-Host "$gone names of the kind $of would go at once, more than a third of them. Nothing was taken out: see what changed, and take them out by hand if they are closed."; exit 1 }
        }
        if ($closed.Count -gt 0) { Save-Groups @(foreach ($group in $groups) { $group.ids = @($group.ids | Where-Object { -not $closed["$($group.kind)`t$_"] }); if ($group.ids.Count -gt 0) { $group } }) }
        Write-Host "$($closed.Count) closed gaps taken out of $listName."
        exit 0
    }
    foreach ($gap in $gaps) { if (-not $waits["$($gap.Of)`t$($gap.Name)"]) { $faults.Add("$($gap.Line): a new gap. Close it, or name it in $listName under the kind $($gap.Of), with a reason of its own and its item: $($gap.Name)") } }
    foreach ($name in @(Sort-Ordinal @($closed.Keys))) { $faults.Add("$($name.Replace("`t", ' ')): waits in $listName and is no gap any more: take it out (tools\chain.ps1 -Mend)") }
    . (Join-Path $PSScriptRoot 'hand-back-record.ps1')
    $commits = @(Get-ComparedCommits)
    foreach ($commit in $commits) { foreach ($fault in @(Get-CommitFaults $commit $groups $leftFindings)) { if (-not $faults.Contains($fault)) { $faults.Add($fault) } } }
    if ($commits.Count -eq 0) { Write-Host 'Not compared: git gives no commit here, so what left and a new name under an old reason are not seen.' }
    elseif (-not $shared) { Write-Host 'Compared with HEAD alone: there is no commit here that it shares with origin/main, so what HEAD itself changed is not seen.' }
    $faults | ForEach-Object { Write-Host $_ }
    if ($faults.Count -gt 0) { Write-Host "The chain does not hold: $($faults.Count) thing(s) to correct."; exit 1 }
    $counted = @(foreach ($of in $kinds + $notWalked) { "$of $(@($waits.Keys | Where-Object { $_.StartsWith("$of`t") }).Count)" }) -join ', '
    Write-Host "The chain holds: $($decisions.Count) decisions, $($rules.Count) rules, $($steps.Count) practices, no broken id, and $($waits.Count) gaps that wait by name ($counted)."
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
    Write-Count @($gaps | Where-Object { $_.Id -ceq $rules[$Rule].Id -and ($rules[$Rule].Of, 'unheld') -ccontains $_.Of })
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
