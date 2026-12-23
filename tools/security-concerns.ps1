<#
.SYNOPSIS
Writes docs\axKit\security-concerns.md, the page of the security concerns, from docs\axKit\security-concerns.json and
the rules of docs\axKit\security.json; or checks that the page is current (-Check).

.DESCRIPTION
The security record (docs\axKit\security.json, tools\security.ps1) says rule by rule what the code holds. This page
is the level above it, by concern: what could happen to the user through axKit, what was decided about each event
and why (the maintainer, 2026-12-23: "any security concerns that we have addressed and the rationale behind our
decision, such as when we decide to allow a user to do something that could have implications and for some of those
we raise a confirmation. so that we realize that there are issues and we understand what the protections are").

The source is docs\axKit\security-concerns.json: its closed lists (decisions, actors) and its concerns, each with who
could bring it about, the decision, why, whose decision, the rules of the record that protect against it, the place
that raises its confirmation (type and member, never a line number) with the specification section that gives its
words, its cost, what remains and where it is stated.

The page is for reading with a screen reader: headings and short labelled lines, no table. First a short head (the
script's own words; the file's about says what each member is and is not printed); then every concern in one line,
grouped by decision in the order of the file's list decisions (what is allowed knowingly first, then what is said,
what raises a confirmation, what is refused, what is outside the threat model, what is open), the words first and the
id last, so that "what we allow knowingly" is one list to read through and "what raises a confirmation" another;
then each concern in full in the same groups, its heading the concern's words with the id at their end, its rules
by their ids alone and a confirmation's member of the code as its last line; then the ids by who, by decision; then
every rule named, once, by its id and its sentence whole, taken from security.json (a cut at the first full stop
dropped a rule's stated limit). A rule's sentence is never typed into the concerns' file.

Before it writes, the script holds what the page needs: every concern with its members, its decision and its who of
the file's lists, every rule it names a rule of security.json, and a yes that lasts with how it is taken back. Everything else (the ids in order, every rule of
the record under a concern, a confirmation's type and member there in src) is
tests\AxKit.Tests\SecurityConcernsTests.cs.

-Check writes nothing and exits with 1 when the page on disk is not what the two files give; then run the script
without -Check and commit the page. tools\pages.ps1 runs it with the other pages. The script stays ASCII.

.EXAMPLE
  .\tools\security-concerns.ps1          write the page
  .\tools\security-concerns.ps1 -Check   say whether it is current

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\security-concerns.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
$sourcePath = Join-Path $root 'docs\axKit\security-concerns.json'
$recordPath = Join-Path $root 'docs\axKit\security.json'
$documentPath = Join-Path $root 'docs\axKit\security-concerns.md'
$data = [IO.File]::ReadAllText($sourcePath, [Text.Encoding]::UTF8) | ConvertFrom-Json
$record = [IO.File]::ReadAllText($recordPath, [Text.Encoding]::UTF8) | ConvertFrom-Json

# A text as one line of the page: no line break inside it.
function Format-Line([string]$text) {
    return ($text -replace '\s*\r?\n\s*', ' ')
}

# A count of concerns in words: "1 concern", "8 concerns".
function Format-Count([int]$count) {
    if ($count -eq 1) { return '1 concern' }
    return "$count concerns"
}

# A concern's sentence without its last full stop, so that its id can follow it in brackets.
function Format-Concern($concern) {
    return "$((Format-Line "$($concern.concern)").TrimEnd('.')) ($($concern.id))"
}

# Each rule's sentence, whole: a cut at the first full stop loses a rule's stated limit, and cuts inside ".old.".
$sentences = @{}
foreach ($rule in @($record.rules)) { $sentences["$($rule.id)"] = Format-Line "$($rule.rule)" }

$decisions = @($data.decisions)
$actors = @($data.actors)
$concerns = @($data.concerns)
$decisionIds = @($decisions | ForEach-Object { "$($_.id)" })
$actorIds = @($actors | ForEach-Object { "$($_.id)" })

# What the page needs of the file, before anything is written.
$problems = New-Object System.Collections.Generic.List[string]
if (-not "$($data.about)".Trim()) { $problems.Add('the file has no about.') }
if ($decisions.Count -eq 0) { $problems.Add('the file has no decisions.') }
if ($actors.Count -eq 0) { $problems.Add('the file has no actors.') }
foreach ($one in $decisions) {
    foreach ($member in 'id', 'heading', 'means') { if (-not "$($one.$member)".Trim()) { $problems.Add("a decision has no $member.") } }
}
foreach ($one in $actors) {
    foreach ($member in 'id', 'means') { if (-not "$($one.$member)".Trim()) { $problems.Add("an actor has no $member.") } }
}
$place = 0
foreach ($concern in $concerns) {
    $place++
    $name = if ("$($concern.id)".Trim()) { "$($concern.id)" } else { "concern $place" }
    foreach ($member in 'id', 'concern', 'decision', 'why', 'decidedBy', 'cost', 'remains') {
        if (-not "$($concern.$member)".Trim()) { $problems.Add("$name has no $member.") }
    }
    if ("$($concern.decision)".Trim() -and $decisionIds -cnotcontains "$($concern.decision)") { $problems.Add("$name has the decision '$($concern.decision)', which is none of the file's decisions.") }
    if (@($concern.who).Count -eq 0) { $problems.Add("$name has no who.") }
    foreach ($actor in @($concern.who)) {
        if ($actorIds -cnotcontains "$actor") { $problems.Add("$name names '$actor' in who, which is none of the file's actors.") }
    }
    foreach ($id in @($concern.rules)) {
        if (-not $sentences.ContainsKey("$id")) { $problems.Add("$name names the rule '$id', which is no rule of docs\axKit\security.json.") }
    }
    if ($null -ne $concern.confirmation) {
        foreach ($member in 'type', 'member', 'words') { if (-not "$($concern.confirmation.$member)".Trim()) { $problems.Add("$name has a confirmation without its $member.") } }
    }
    if ("$($concern.decision)" -ceq 'asked-once' -and -not "$($concern.takenBack)".Trim()) { $problems.Add("$name is asked-once and has no takenBack.") }
    if (@($concern.where).Count -eq 0) { $problems.Add("$name has no where.") }
}
if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host "security-concerns: $_" }
    Write-Host "docs/axKit/security-concerns.json does not hold: $($problems.Count) line(s) above to correct."
    exit 1
}

$actorWords = @{}
foreach ($one in $actors) { $actorWords["$($one.id)"] = "$($one.means)" }

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# The security concerns')
$lines.Add('')
$lines.Add('Written by `tools/security-concerns.ps1` from `docs/axKit/security-concerns.json` and the rules of')
$lines.Add('`docs/axKit/security.json`; never edit it by hand. `tests/AxKit.Tests/SecurityConcernsTests` holds the file to the')
$lines.Add('record and to the code: every rule of the record stands under a concern, and every confirmation named is in `src`.')
$lines.Add('')
$lines.Add('What this page is for: to know what could happen to the user through axKit, what was decided about each such')
$lines.Add('event and why, so that the issues are known and the protections against them understood. What is allowed knowingly')
$lines.Add('is one list, what raises a confirmation another, what is refused a third; what axKit does not defend against is')
$lines.Add('said as plainly as what it does. Each rule a concern names is in full in the security record,')
$lines.Add('`docs/axKit/security.md`; what axKit defends against and what it leaves to Windows is `docs/axKit/threat-model.md`.')
$lines.Add('Nothing stands here that a specification, the threat model or the security record does not state: a weakness that')
$lines.Add('is not mended is on the private list, never on this page.')
$lines.Add('')
$lines.Add('The page has four parts. First every concern in one line, grouped by what was decided, the words first and the id')
$lines.Add('last. Then each concern in full, in the same groups: who could bring it about, why it was decided so, whose decision')
$lines.Add('it was, what it costs the user in daily use, what is still possible after it, for a yes that lasts how it is taken')
$lines.Add('back, where it is stated, the ids of the rules that protect against it and, for a confirmation, last, the section')
$lines.Add('that gives its words and the member of the code that raises it. Then the ids by who could bring a concern about.')
$lines.Add('Then every rule named, once, by its id and its sentence. An id, SC-1 on, is never reused and never renumbered.')
$lines.Add('')
$lines.Add('## Every concern, one line each')
foreach ($decision in $decisions) {
    $under = @($concerns | Where-Object { "$($_.decision)" -ceq "$($decision.id)" })
    $lines.Add('')
    $lines.Add("$(Format-Line $decision.heading), $(Format-Count $under.Count). $(Format-Line $decision.means)")
    $lines.Add('')
    foreach ($concern in $under) { $lines.Add("- $(Format-Concern $concern)") }
}

foreach ($decision in $decisions) {
    $under = @($concerns | Where-Object { "$($_.decision)" -ceq "$($decision.id)" })
    $lines.Add('')
    $lines.Add("## $(Format-Line $decision.heading)")
    foreach ($concern in $under) {
        $lines.Add('')
        $lines.Add("### $(Format-Concern $concern)")
        $lines.Add('')
        $lines.Add("- Who: $((@($concern.who) | ForEach-Object { $actorWords["$_"] }) -join '; ')")
        $lines.Add("- Why: $(Format-Line $concern.why)")
        $lines.Add("- Decided by: $(Format-Line $concern.decidedBy)")
        $lines.Add("- Cost: $(Format-Line $concern.cost)")
        $lines.Add("- Remains: $(Format-Line $concern.remains)")
        if ("$($concern.takenBack)".Trim()) { $lines.Add("- Taken back: $(Format-Line $concern.takenBack)") }
        $lines.Add("- Stated in: $((@($concern.where) | ForEach-Object { Format-Line $_ }) -join '; ')")
        $ruleIds = @($concern.rules)
        if ($ruleIds.Count -eq 0) { $lines.Add('- Rules: none') } else { $lines.Add("- Rules: $($ruleIds -join ', ')") }
        if ($null -ne $concern.confirmation) {
            $lines.Add("- Confirmation: its words are in $(Format-Line $concern.confirmation.words); raised in the code by $($concern.confirmation.type).$($concern.confirmation.member)")
        }
    }
}

$lines.Add('')
$lines.Add('## By who could bring it about')
foreach ($actor in $actors) {
    $by = @($concerns | Where-Object { @($_.who) -ccontains "$($actor.id)" })
    $lines.Add('')
    $lines.Add("### $(Format-Line $actor.means), $(Format-Count $by.Count)")
    $lines.Add('')
    foreach ($decision in $decisions) {
        $ids = @($by | Where-Object { "$($_.decision)" -ceq "$($decision.id)" } | ForEach-Object { "$($_.id)" })
        if ($ids.Count -gt 0) { $lines.Add("- $($decision.id): $($ids -join ', ')") }
    }
}

# Every rule a concern names, once, in the record's order, with the concerns it stands under.
$lines.Add('')
$lines.Add('## The rules named, each once')
$lines.Add('')
$lines.Add('Each rule in full, with its reason, its cost and its places in the code, is in `docs/axKit/security.md`.')
$lines.Add('')
foreach ($rule in @($record.rules)) {
    $namedBy = @($concerns | Where-Object { @($_.rules) -ccontains "$($rule.id)" } | ForEach-Object { "$($_.id)" })
    if ($namedBy.Count -gt 0) { $lines.Add("- $($rule.id), under $($namedBy -join ', '): $($sentences["$($rule.id)"])") }
}

# The ids of concerns that went, each kept out of use with the reason it went.
$retired = @($data.retired | Where-Object { $_ })
if ($retired.Count -gt 0) {
    $lines.Add('')
    $lines.Add('## Retired ids')
    $lines.Add('')
    foreach ($gone in $retired) {
        $lines.Add("- $($gone.id): $(Format-Line $gone.why)")
    }
}

$text = ($lines -join "`r`n") + "`r`n"
$summary = "$($concerns.Count) concerns, " + (($decisions | ForEach-Object { $id = "$($_.id)"; "$(@($concerns | Where-Object { "$($_.decision)" -ceq $id }).Count) $id" }) -join ', ')
if ($Check) {
    $current = if (Test-Path $documentPath) { [IO.File]::ReadAllText($documentPath) } else { '' }
    # Line endings aside: the checkout's are native, LF on CI.
    if (($current -replace "`r`n", "`n") -cne ($text -replace "`r`n", "`n")) {
        Write-Host 'docs/axKit/security-concerns.md is not what docs/axKit/security-concerns.json and docs/axKit/security.json give: run tools\security-concerns.ps1 and commit the page.'
        exit 1
    }

    Write-Host "docs/axKit/security-concerns.md is current: $summary."
    exit 0
}

[IO.File]::WriteAllText($documentPath, $text, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Wrote docs/axKit/security-concerns.md: $summary."
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0
