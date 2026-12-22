<#
.SYNOPSIS
Writes docs\axKit\security.md, the page of the security record, from docs\axKit\security.json and the comments in src
that name its rules; or checks that the page is current (-Check).

.DESCRIPTION
The source is docs\axKit\security.json (docs\axKit\road-to-6.1.md stage 2 point 3): every security rule built today,
each with its reason, its cost, whether it may be turned back, what holds it and the rule of docs\axKit\rules.json it
comes under. The places that hold a rule carry a comment on the line above, "// Security rule SR-n: <the rule's first
words>."; the page names each such place by its file and its member (the type and the member the comment stands in or
above, never a line number, which moves with every edit above it), as tools\outside-calls.ps1 names a call.

The page is for reading with a screen reader: first a short index, one line a rule, grouped under the rules of
rules.json; then each rule in full, with its heldNote where its holders run only outside a plain test.ps1. What holds
the file to the code (every entry whole, every holder there, every rule with its comment, every comment in its rule's
words, the member places the files of its comments) is tests\AxKit.Tests\SecurityRecordTests.cs.

-Check writes nothing and exits with 1 when the page on disk is not what the file and the comments give; then run the
script without -Check and commit the page. tools\pages.ps1 runs it with the other pages. The script stays ASCII.

.EXAMPLE
  .\tools\security.ps1          write the page
  .\tools\security.ps1 -Check   say whether it is current

.ROLE
  Group: pages
  For: scripts
  Example: .\tools\security.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path | Split-Path -Parent
. (Join-Path $root 'tools\ordinal.ps1')
$sourcePath = Join-Path $root 'docs\axKit\security.json'
$rulesPath = Join-Path $root 'docs\axKit\rules.json'
$documentPath = Join-Path $root 'docs\axKit\security.md'
$data = [IO.File]::ReadAllText($sourcePath, [Text.Encoding]::UTF8) | ConvertFrom-Json
$bundleRules = ([IO.File]::ReadAllText($rulesPath, [Text.Encoding]::UTF8) | ConvertFrom-Json).rules

# The comment that names a rule, alone on its line, and the declarations a member is named by: the same patterns as
# tools\outside-calls.ps1's, so that both pages name a place alike.
$marker = [regex]'^\s*//\s*Security rule (SR-\d+):'
$declaration = [regex]'^\s*(?:(?:public|private|protected|internal|static|async|override|virtual|sealed|partial|unsafe|extern)\s+)+(?!class\b|record\b|struct\b|interface\b|enum\b|readonly\b|const\b|event\b|delegate\b)[\w<>\[\],.?()\s]*?\b(\w+)\s*(?:\(|=>|\{|$)'
$typeDeclaration = [regex]'^\s*(?:\w+\s+)*(?:class|record|struct|interface)\s+(\w+)'
# A field given its value on the line (a list a rule's comment stands in), asked only where no member is declared.
$fieldDeclaration = [regex]'^\s*(?:(?:public|private|protected|internal|static|readonly)\s+)+[^=;]*?\b(\w+)\s*=(?!>)'

# The member a line declares, a field among them; null for none.
function Get-Declared([string]$line) {
    if ($typeDeclaration.IsMatch($line)) { return $null }
    $d = $declaration.Match($line)
    if ($d.Success) { return $d.Groups[1].Value }
    $f = $fieldDeclaration.Match($line)
    if ($f.Success) { return $f.Groups[1].Value }
    return $null
}

# The outermost type declared above line $index, as outside-calls.ps1 finds it.
function Get-OuterType([string[]]$lines, [int]$index) {
    $type = $null
    $typeIndent = [int]::MaxValue
    for ($j = $index; $j -ge 0; $j--) {
        $t = $typeDeclaration.Match($lines[$j])
        if ($t.Success) {
            $indent = $lines[$j].Length - $lines[$j].TrimStart().Length
            if ($indent -lt $typeIndent) { $type = $t.Groups[1].Value; $typeIndent = $indent }
        }
    }
    return $type
}

# The member a comment on line $index names: the declaration right below it when the comment stands above one (past
# the doc comment and the attributes between), else the member it stands in; "Type.Member", or the type alone.
function Get-PlaceMember([string[]]$lines, [int]$index) {
    $next = $index + 1
    while ($next -lt $lines.Count -and ($lines[$next].TrimStart().StartsWith('//') -or $lines[$next].TrimStart().StartsWith('['))) { $next++ }
    if ($next -lt $lines.Count) {
        $t = $typeDeclaration.Match($lines[$next])
        if ($t.Success) {
            # A type: named alone, or after the type it is declared in.
            $indent = $lines[$next].Length - $lines[$next].TrimStart().Length
            for ($j = $index - 1; $j -ge 0; $j--) {
                $o = $typeDeclaration.Match($lines[$j])
                if ($o.Success -and ($lines[$j].Length - $lines[$j].TrimStart().Length) -lt $indent) { return "$($o.Groups[1].Value).$($t.Groups[1].Value)" }
            }
            return $t.Groups[1].Value
        }
        $declared = Get-Declared $lines[$next]
        if ($null -ne $declared) {
            $type = Get-OuterType $lines $next
            if ($null -eq $type) { return $declared }
            return "$type.$declared"
        }
    }
    $member = $null
    for ($j = $index - 1; $j -ge 0 -and $null -eq $member; $j--) {
        $member = Get-Declared $lines[$j]
    }
    $type = Get-OuterType $lines ($index - 1)
    if ($null -eq $member) { return $type }
    if ($null -eq $type) { return $member }
    return "$type.$member"
}

# Every place of each rule: "file: member", once each.
$places = @{}
$srcRoot = Join-Path $root 'src'
foreach ($file in [IO.Directory]::GetFiles($srcRoot, '*.cs', [IO.SearchOption]::AllDirectories)) {
    $relative = $file.Substring($root.Length + 1).Replace('\', '/')
    if ($relative -match '/(bin|obj)/') { continue }
    $lines = [IO.File]::ReadAllLines($file, [Text.Encoding]::UTF8)
    for ($i = 0; $i -lt $lines.Count; $i++) {
        $m = $marker.Match($lines[$i])
        if (-not $m.Success) { continue }
        $id = $m.Groups[1].Value
        if (-not $places.ContainsKey($id)) { $places[$id] = New-Object System.Collections.Generic.List[string] }
        $place = "$relative, $(Get-PlaceMember $lines $i)"
        if (-not $places[$id].Contains($place)) { $places[$id].Add($place) }
    }
}

# A text as one line of the page: no line break inside it.
function Format-Line([string]$text) {
    return ($text -replace '\s*\r?\n\s*', ' ')
}

$entries = @($data.rules)
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# The security record')
$lines.Add('')
$lines.Add('Written by `tools/security.ps1` from `docs/axKit/security.json` and the `// Security rule SR-n:` comments in `src`;')
$lines.Add('never edit it by hand. `tests/AxKit.Tests/SecurityRecordTests` holds the file to the code: every entry whole, every')
$lines.Add('holder there, every rule with its comment at the place that holds it, every comment in its rule''s own first words,')
$lines.Add('and the record''s places the files its comments are in.')
$lines.Add('A change to a line under such a comment is a change of the highest class (`docs/axKit/working-process.md`).')
$lines.Add('')
$lines.Add((Format-Line $data.about))
$lines.Add('')
$lines.Add('What none of these rules is for, in the words of `docs/axKit/threat-model.md`: "axKit does not defend against code already running as the user: such code reads what the user reads, can read a process''s memory, its command line and its environment, and can send a window keys."')
$lines.Add('')
$lines.Add('## Index')
foreach ($bundleRule in $bundleRules) {
    $under = @($entries | Where-Object { $_.under -eq $bundleRule.id })
    if ($under.Count -eq 0) { continue }
    $lines.Add('')
    $lines.Add("### Under $($bundleRule.id), $($under.Count) rule(s)")
    $lines.Add('')
    foreach ($entry in $under) {
        $lines.Add("- $($entry.id): $(Format-Line $entry.rule)")
    }
}

$lines.Add('')
$lines.Add('## Each rule in full')
foreach ($entry in $entries) {
    $lines.Add('')
    $lines.Add("### $($entry.id)")
    $lines.Add('')
    $lines.Add("- Rule: $(Format-Line $entry.rule)")
    $lines.Add("- Under: $($entry.under)")
    $lines.Add("- Why: $(Format-Line $entry.why)")
    $lines.Add("- Cost: $(Format-Line $entry.cost)")
    $lines.Add("- Turn back: $(Format-Line $entry.turnBack)")
    $held = @($entry.heldBy)
    if ($held.Count -eq 0) { $lines.Add('- Held by: nothing yet, reported') } else { $lines.Add("- Held by: $($held -join ', ')") }
    # Where the holders run only outside a plain test.ps1 (a window script, the slow set), the record says so.
    if ($entry.heldNote) { $lines.Add("- Holders run: $(Format-Line $entry.heldNote)") }
    $where = New-Object System.Collections.Generic.List[string]
    if ($places.ContainsKey($entry.id)) { foreach ($place in (Sort-Ordinal @($places[$entry.id]))) { $where.Add($place) } }
    foreach ($file in @($entry.where)) { if ($file) { $where.Add("$file, outside src") } }
    if ($where.Count -eq 0) { $lines.Add('- Where: no place') } else { $lines.Add("- Where: $($where -join '; ')") }
}

# The ids of rules that went, each kept out of use with the reason it went.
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
$placeCount = 0
foreach ($key in $places.Keys) { $placeCount += $places[$key].Count }
$summary = "$($entries.Count) rules, $placeCount places in src"
if ($Check) {
    $current = if (Test-Path $documentPath) { [IO.File]::ReadAllText($documentPath) } else { '' }
    # Line endings aside: the checkout's are native, LF on CI.
    if (($current -replace "`r`n", "`n") -cne ($text -replace "`r`n", "`n")) {
        Write-Host 'docs/axKit/security.md is not what docs/axKit/security.json and the comments in src give: run tools\security.ps1 and commit the page.'
        exit 1
    }

    Write-Host "docs/axKit/security.md is current: $summary."
    exit 0
}

[IO.File]::WriteAllText($documentPath, $text, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Wrote docs/axKit/security.md: $summary."
# An exit code of its own: without it the caller reads the code of whatever ran before (tools\pages.ps1).
exit 0
