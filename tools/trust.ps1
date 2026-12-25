<#
.SYNOPSIS
Writes docs\axKit\trust.md, the page of the table of trust, from docs\axKit\trust.json; or checks that the page is
current (-Check).

.DESCRIPTION
The source is docs\axKit\trust.json (the maintainer, 2026-12-25: the decisions written down, the list of protected
apps kept clear, and the handling of axHelp and of locked workflows over the secure channel, in one place): the
protected apps, each with its state; the apps that are not protected by a decision; stored data, whose one unit is
the database (the member databases; his answers of the evening of 2026-12-25); the proved askers; the secure
channel that proves them; the acts kept for proved askers; the proposals and the ordinary apps with an inbox. Every
entry names where it was decided. One more list stands apart: what is proposed and under analysis, which is not
decided and is never written as decided; each of its entries names where it was said.

The page is for reading with a screen reader in two minutes: first "In short", one line a list; then each list under
its heading, one entry under its own heading, in short lines, and no table of columns. The entries stand in the
file's order, which is the order they were decided to be read in; nothing is sorted.

The script also holds the file to itself: every state one of the file's states, every app once, every id once, every
asker an act names one of the proved askers, every proved asker with at least one act, and every entry with at least
one decision of a known kind (plan, spec, capabilities, answer, design) that has each of its fields; and the state
"proposed, under analysis" on every entry of the list of what is proposed and on no other entry. What the
documents and the code must hold to the file (SPEC AX-11.25, plan statement 75, the flags of capabilities.json, the
code's sensitive apps, and that each decision named is there) is tests\AxKit.Tests\TrustTests.cs.

-Check writes nothing and exits with 1 when the page on disk is not what the file gives, or when the file does not
hold; then correct the file, run the script without -Check and commit the page. tools\pages.ps1 runs it with the other
pages. The script stays ASCII.

.EXAMPLE
  .\tools\trust.ps1          write the page
  .\tools\trust.ps1 -Check   say whether it is current

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\trust.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
$sourcePath = Join-Path $root 'docs\axKit\trust.json'
$documentPath = Join-Path $root 'docs\axKit\trust.md'
$data = [IO.File]::ReadAllText($sourcePath, [Text.Encoding]::UTF8) | ConvertFrom-Json

# A member of an entry, or nothing when the entry does not have it.
function Get-Word($entry, [string]$name) {
    if ($null -eq $entry) { return $null }
    $member = $entry.PSObject.Properties[$name]
    if ($null -eq $member) { return $null }
    return $member.Value
}

$problems = New-Object System.Collections.Generic.List[string]
$stateIds = @($data.states | ForEach-Object { "$($_.id)" })
$kinds = @{
    'plan' = @('at')
    'spec' = @('at')
    'capabilities' = @('at')
    'answer' = @('at', 'question', 'answer')
    'design' = @('at', 'what')
}

# One decision as the page says it; the kinds are the file's five.
function Format-Decision($decision) {
    switch -CaseSensitive ("$($decision.in)") {
        'plan' { return "plan.md, statement $($decision.at)." }
        'spec' { return "SPEC $($decision.at)." }
        'capabilities' { return "capabilities.json, $($decision.at)." }
        'answer' { return "His answer of $($decision.at). Asked: $($decision.question) Answered: $($decision.answer)" }
        'design' { return "A design he reviewed, $($decision.at). $($decision.what)" }
    }
    return "$($decision.in) $($decision.at)"
}

# Holds the decisions of one entry: at least one, each of a known kind with each of its fields. What is proposed
# names where it was said, in the member said, in the same form.
function Test-Decisions([string]$name, $entry, [string]$member = 'decided') {
    $decisions = @(Get-Word $entry $member | Where-Object { $null -ne $_ })
    if ($decisions.Count -eq 0) { $problems.Add("$name names no decision: say where it was $(if ($member -ceq 'said') { 'said' } else { 'decided' }).") ; return }
    foreach ($decision in $decisions) {
        $kind = "$(Get-Word $decision 'in')"
        if (-not $kinds.ContainsKey($kind)) { $problems.Add("$name names a decision of the kind '$kind': the kinds are plan, spec, capabilities, answer and design.") ; continue }
        foreach ($field in $kinds[$kind]) {
            if (-not "$(Get-Word $decision $field)".Trim()) { $problems.Add("$name names a decision of the kind '$kind' without its $field.") }
        }
    }
}

# Holds a state to the file's list. The state of what is proposed stands on no entry of the decided lists.
$proposedState = 'proposed, under analysis'
function Test-State([string]$name, $entry) {
    $state = "$(Get-Word $entry 'state')"
    if ($stateIds -cnotcontains $state) { $problems.Add("$name has the state '$state', which is none of the file's states.") }
    elseif ($state -ceq $proposedState) { $problems.Add("$name has the state '$state': what is only proposed stands in the list of what is proposed, never among what is decided.") }
}

# Holds the texts an entry must have.
function Test-Words([string]$name, $entry, [string[]]$fields) {
    foreach ($field in $fields) {
        if (-not "$(Get-Word $entry $field)".Trim()) { $problems.Add("$name does not say its $field.") }
    }
}

if ($stateIds.Count -eq 0) { $problems.Add('The file has no states.') }
foreach ($state in @($data.states)) { Test-Words "The state '$($state.id)'" $state @('id', 'what') }

# The apps: each once across the three lists of the protected apps.
$seenApps = @{}
function Test-App([string]$name, $entry) {
    $app = "$(Get-Word $entry 'app')"
    if (-not $app.Trim()) { $problems.Add("$name has an entry without its app.") ; return }
    if ($seenApps.ContainsKey($app)) { $problems.Add("$app stands twice among the protected apps, the pending and the not protected.") }
    $seenApps[$app] = $true
    if (-not ((Get-Word $entry 'inBundle') -is [bool])) { $problems.Add("$app does not say inBundle, true or false.") }
    Test-Decisions $app $entry
}
Test-Words 'The protected apps' $data.protected @('means')
Test-Decisions 'The protected apps' $data.protected
foreach ($entry in @($data.protected.apps)) { Test-App 'The protected apps' $entry; Test-State "$($entry.app)" $entry; Test-Words "$($entry.app)" $entry @('holds') }
foreach ($entry in @($data.protected.pending)) { Test-App 'The pending apps' $entry; Test-Words "$($entry.app)" $entry @('waitsFor') }
foreach ($entry in @($data.protected.notProtected)) {
    Test-App 'The apps not protected' $entry
    Test-Words "$($entry.app)" $entry @('why', 'says')
    if (-not ((Get-Word $entry 'stillSensitiveInCode') -is [bool])) { $problems.Add("$($entry.app) does not say stillSensitiveInCode, true or false.") }
}

# Stored data: the database as the one unit, in parts.
Test-Words 'Stored data' $data.databases @('means')
Test-State 'Stored data' $data.databases
Test-Decisions 'Stored data' $data.databases
$seenData = @{}
foreach ($part in @($data.databases.parts)) {
    if ($seenData.ContainsKey("$($part.id)")) { $problems.Add("The part '$($part.id)' of the stored data is written twice.") }
    $seenData["$($part.id)"] = $true
    Test-Words "The part '$($part.id)' of the stored data" $part @('id', 'what')
}
if ($seenData.Count -eq 0) { $problems.Add('The stored data has no parts.') }

# The proved askers, the channel and the acts.
$askerNames = @{}
Test-Words 'The proved askers' $data.askers @('means')
Test-Decisions 'The proved askers' $data.askers
foreach ($asker in @($data.askers.proved)) {
    $id = "$($asker.id)"
    if ($askerNames.ContainsKey($id)) { $problems.Add("The asker '$id' is written twice.") }
    $askerNames[$id] = "$($asker.name)"
    Test-Words "The asker '$id'" $asker @('id', 'name', 'provedBy', 'otherwise')
    Test-State "The asker '$id'" $asker
    Test-Decisions "The asker '$id'" $asker
}
Test-Words 'The secure channel' $data.channel @('name', 'means', 'notAgainst')
Test-State 'The secure channel' $data.channel
$seenParts = @{}
foreach ($part in @($data.channel.parts)) {
    if ($seenParts.ContainsKey("$($part.id)")) { $problems.Add("The channel's part '$($part.id)' is written twice.") }
    $seenParts["$($part.id)"] = $true
    Test-Words "The channel's part '$($part.id)'" $part @('id', 'what')
    Test-Decisions "The channel's part '$($part.id)'" $part
}
if ($seenParts.Count -eq 0) { $problems.Add('The secure channel has no parts.') }
$seenActs = @{}
$actsOf = @{}
Test-Words 'The acts' $data.acts @('means')
foreach ($act in @($data.acts.reserved)) {
    $id = "$($act.id)"
    if ($seenActs.ContainsKey($id)) { $problems.Add("The act '$id' is written twice.") }
    $seenActs[$id] = $true
    Test-Words "The act '$id'" $act @('id', 'act', 'how')
    Test-Decisions "The act '$id'" $act
    $ofAct = @(Get-Word $act 'askers' | Where-Object { $null -ne $_ })
    if ($ofAct.Count -eq 0) { $problems.Add("The act '$id' names no proved asker.") }
    foreach ($asker in $ofAct) {
        if (-not $askerNames.ContainsKey("$asker")) { $problems.Add("The act '$id' names the asker '$asker', which is none of the proved askers.") ; continue }
        if (-not $actsOf.ContainsKey("$asker")) { $actsOf["$asker"] = New-Object System.Collections.Generic.List[string] }
        $actsOf["$asker"].Add($id)
    }
}
foreach ($id in @($data.askers.proved | ForEach-Object { "$($_.id)" })) {
    if (-not $actsOf.ContainsKey($id)) { $problems.Add("The asker '$id' has no act: a proved asker that may do nothing past a program is no entry of this table.") }
}

# The proposals and the ordinary apps with an inbox.
Test-Words 'The proposals' $data.proposals @('means')
Test-State 'The proposals' $data.proposals
Test-Decisions 'The proposals' $data.proposals
foreach ($part in @($data.proposals.parts)) { Test-Words "The proposals' part '$($part.id)'" $part @('id', 'what') }
foreach ($entry in @($data.proposals.inboxApps)) {
    Test-Words "The inbox app '$($entry.app)'" $entry @('app', 'says')
    Test-State "The inbox app '$($entry.app)'" $entry
    Test-Decisions "The inbox app '$($entry.app)'" $entry
    if (@($data.protected.apps | Where-Object { "$($_.app)" -ceq "$($entry.app)" }).Count -gt 0) { $problems.Add("$($entry.app) is a protected app and an ordinary app with an inbox: it is one or the other.") }
}

# What is proposed and under analysis: each with that state and no other, and where it was said.
if ($stateIds -cnotcontains $proposedState) { $problems.Add("The file's states do not have '$proposedState'.") }
Test-Words 'What is proposed' $data.proposed @('means')
$seenProposed = @{}
foreach ($entry in @($data.proposed.entries)) {
    $id = "$($entry.id)"
    if ($seenProposed.ContainsKey($id)) { $problems.Add("The proposal '$id' is written twice.") }
    $seenProposed[$id] = $true
    Test-Words "The proposal '$id'" $entry @('id', 'what', 'how', 'mayBeTakenBack')
    if ("$(Get-Word $entry 'state')" -cne $proposedState) { $problems.Add("The proposal '$id' has the state '$(Get-Word $entry 'state')': what is proposed and under analysis is never written as decided.") }
    if ($null -ne (Get-Word $entry 'decided')) { $problems.Add("The proposal '$id' names a decision: what is proposed names where it was said, in the member said.") }
    Test-Decisions "The proposal '$id'" $entry 'said'
}

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host "trust: $_" }
    Write-Host "docs/axKit/trust.json does not hold: $($problems.Count) line(s) above to correct."
    exit 1
}

$lines = New-Object System.Collections.Generic.List[string]
function Add-Decisions($entry) {
    $lines.Add('- Decided in:')
    foreach ($decision in @($entry.decided)) { $lines.Add("  - $(Format-Decision $decision)") }
}
function Join-Names($names) {
    $list = @($names)
    if ($list.Count -eq 0) { return 'none' }
    return ($list -join ', ')
}

$built = @($data.protected.apps | Where-Object { "$($_.state)" -ceq 'built' })
$decidedApps = @($data.protected.apps | Where-Object { "$($_.state)" -cne 'built' })

$lines.Add('# The table of trust')
$lines.Add('')
$lines.Add('Written by `tools/trust.ps1` from `docs/axKit/trust.json`; never edit it by hand. `tests/AxKit.Tests/TrustTests`')
$lines.Add('holds SPEC AX-11.25, plan statement 75, the flags of `docs/axKit/capabilities.json` and the code''s sensitive apps')
$lines.Add('to the file, and every decision it names to the document that holds it.')
$lines.Add('')
$lines.Add('## In short')
$lines.Add('')
$lines.Add("- Protected apps, built: $(Join-Names @($built | ForEach-Object { $_.app })).")
$lines.Add("- Protected apps, decided and not built: $(Join-Names @($decidedApps | ForEach-Object { $_.app })).")
$lines.Add("- His decision pending: $(Join-Names @($data.protected.pending | ForEach-Object { $_.app })).")
$lines.Add("- Not protected, by a decision: $(Join-Names @($data.protected.notProtected | ForEach-Object { "$($_.app) ($($_.why))" })).")
$lines.Add("- Stored data, one unit, the database, encrypted or not, locked or unlocked: $($data.databases.state), in $(@($data.databases.parts).Count) parts.")
$lines.Add("- Proved askers, each decided and not built until the secure channel is built: $(Join-Names @($data.askers.proved | ForEach-Object { $_.name })).")
$lines.Add("- The secure channel: $($data.channel.state), in $(@($data.channel.parts).Count) parts.")
$lines.Add("- Acts kept for proved askers: $(@($data.acts.reserved).Count).")
$lines.Add("- Proposals to a protected app: $($data.proposals.state). Ordinary apps with an inbox: $(Join-Names @($data.proposals.inboxApps | ForEach-Object { $_.app })).")
$lines.Add("- Proposed and under analysis, not decided: $(@($data.proposed.entries).Count).")
$lines.Add('')
$lines.Add('## What the states mean')
$lines.Add('')
foreach ($state in @($data.states)) { $lines.Add("- $($state.id): $($state.what)") }
$lines.Add('')
$lines.Add('## The protected apps')
$lines.Add('')
$lines.Add("$($data.protected.means)")
$lines.Add('')
Add-Decisions $data.protected
foreach ($entry in @($data.protected.apps)) {
    $lines.Add('')
    $lines.Add("### Protected: $($entry.app)")
    $lines.Add('')
    $lines.Add("- State: $($entry.state).")
    if (-not $entry.inBundle) { $lines.Add('- Not an app of the bundle yet.') }
    $lines.Add("- Holds: $($entry.holds)")
    if (Get-Word $entry 'note') { $lines.Add("- Note: $($entry.note)") }
    Add-Decisions $entry
}
foreach ($entry in @($data.protected.pending)) {
    $lines.Add('')
    $lines.Add("### Decision pending: $($entry.app)")
    $lines.Add('')
    $lines.Add("- Waits for: $($entry.waitsFor)")
    if (Get-Word $entry 'leaning') { $lines.Add("- $($entry.leaning)") }
    Add-Decisions $entry
}
foreach ($entry in @($data.protected.notProtected)) {
    $lines.Add('')
    $lines.Add("### Not protected: $($entry.app)")
    $lines.Add('')
    $lines.Add("- Why: $($entry.why).")
    $lines.Add("- $($entry.says)")
    if ($entry.stillSensitiveInCode) { $lines.Add('- In code: still a sensitive app today.') }
    if (Get-Word $entry 'note') { $lines.Add("- Note: $($entry.note)") }
    Add-Decisions $entry
}
$lines.Add('')
$lines.Add('## Stored data')
$lines.Add('')
$lines.Add("$($data.databases.means)")
$lines.Add('')
$lines.Add("- State: $($data.databases.state).")
foreach ($part in @($data.databases.parts)) { $lines.Add("- $($part.what)") }
Add-Decisions $data.databases
$lines.Add('')
$lines.Add('## The proved askers')
$lines.Add('')
$lines.Add("$($data.askers.means)")
$lines.Add('')
Add-Decisions $data.askers
foreach ($asker in @($data.askers.proved)) {
    $lines.Add('')
    $lines.Add("### Asker: $($asker.name)")
    $lines.Add('')
    $lines.Add("- State: $($asker.state).")
    $lines.Add("- Proved by: $($asker.provedBy)")
    $lines.Add("- Otherwise: $($asker.otherwise)")
    $lines.Add('- May do, past a program:')
    foreach ($act in @($data.acts.reserved | Where-Object { @($_.askers) -ccontains "$($asker.id)" })) { $lines.Add("  - $($act.id): $($act.act)") }
    Add-Decisions $asker
}
$lines.Add('')
$lines.Add('## The secure channel')
$lines.Add('')
$lines.Add("$($data.channel.means)")
$lines.Add('')
$lines.Add("- State: $($data.channel.state).")
$lines.Add("- $($data.channel.notAgainst)")
$number = 0
foreach ($part in @($data.channel.parts)) {
    $number++
    $lines.Add('')
    $lines.Add("### Channel, part $($number): $($part.id)")
    $lines.Add('')
    $lines.Add("- $($part.what)")
    Add-Decisions $part
}
$lines.Add('')
$lines.Add('## The acts kept for proved askers')
$lines.Add('')
$lines.Add("$($data.acts.means)")
foreach ($act in @($data.acts.reserved)) {
    $lines.Add('')
    $lines.Add("### $($act.id): $($act.act)")
    $lines.Add('')
    $lines.Add("- Who: $(Join-Names @($act.askers | ForEach-Object { $askerNames["$_"] })).")
    $lines.Add("- How: $($act.how)")
    Add-Decisions $act
}
$lines.Add('')
$lines.Add('## The proposals')
$lines.Add('')
$lines.Add("$($data.proposals.means)")
$lines.Add('')
$lines.Add("- State: $($data.proposals.state).")
foreach ($part in @($data.proposals.parts)) { $lines.Add("- $($part.what)") }
Add-Decisions $data.proposals
foreach ($entry in @($data.proposals.inboxApps)) {
    $lines.Add('')
    $lines.Add("### Ordinary, with an inbox: $($entry.app)")
    $lines.Add('')
    $lines.Add("- State: $($entry.state).")
    $lines.Add("- $($entry.says)")
    Add-Decisions $entry
}

$lines.Add('')
$lines.Add('## Proposed and under analysis, not decided')
$lines.Add('')
$lines.Add("$($data.proposed.means)")
foreach ($entry in @($data.proposed.entries)) {
    $lines.Add('')
    $lines.Add("### $($entry.id), not decided: $($entry.what)")
    $lines.Add('')
    $lines.Add("- State: $($entry.state).")
    $lines.Add("- How: $($entry.how)")
    $lines.Add("- May he take it back: $($entry.mayBeTakenBack)")
    $lines.Add('- Said in:')
    foreach ($decision in @($entry.said)) { $lines.Add("  - $(Format-Decision $decision)") }
}

$text = ($lines -join "`r`n") + "`r`n"
$summary = "$(@($data.protected.apps).Count) protected apps ($($built.Count) built), $(@($data.protected.pending).Count) pending, $(@($data.protected.notProtected).Count) not protected, $(@($data.databases.parts).Count) parts of the stored data, $(@($data.askers.proved).Count) proved askers, $(@($data.channel.parts).Count) parts of the channel, $(@($data.acts.reserved).Count) acts, $(@($data.proposals.inboxApps).Count) apps with an inbox, $(@($data.proposed.entries).Count) proposed and not decided"
if ($Check) {
    $current = if (Test-Path $documentPath) { [IO.File]::ReadAllText($documentPath) } else { '' }
    # Line endings aside: the checkout's are native, LF on CI.
    if (($current -replace "`r`n", "`n") -cne ($text -replace "`r`n", "`n")) {
        Write-Host 'docs/axKit/trust.md is not what docs/axKit/trust.json gives: run tools\trust.ps1 and commit the page.'
        exit 1
    }

    Write-Host "docs/axKit/trust.md is current: $summary."
    exit 0
}

[IO.File]::WriteAllText($documentPath, $text, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Wrote docs/axKit/trust.md: $summary."
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0
