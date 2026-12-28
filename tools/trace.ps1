<#
.SYNOPSIS
Traces the open work of 6 to its decisions: prints, stage by stage, each open item of the releases 6.1 to 6.5 with
the spec ids it names and the line that says when it is done; with -Check, fails on every item that is not whole and
every decided sentence of the documents that no open item names; with -Gate <stage>, says whether a stage may close.

.DESCRIPTION
The rule it holds (rules.json, items): open work has one place, the priorities list, and an item of 6 says where it
is written and when it is done, so that the order of the work is read from the list and never from a text file
found by care (the tooling plan of 2026-12-25, failure 9 and the gate "Push: every open item of 6 whole; every
decided sentence tied to an item").

The list is ..\axkit-management\priorities beside the checkout (tools\siblings.ps1), or the folder -Lists names (a
path from the current folder or a full one). Its items are read by tools\items.ps1, as every script reads them. The
items traced are the open ones whose Release is 6.1, 6.2, 6.3, 6.4 or 6.5 (the five phases of 6, docs/axKit/plan.md);
6.6, 7.0 and Later are not traced.

Without a switch it prints, for each stage in the order of the list's Stage options (the items without a Stage
last), each traced item in its Order: its Order and title, the spec ids its "Where it is written" names (as written,
not looked up), and the words after "Done when:" in its Notes. Exit code 0.

-Check prints one line a fault and ends with a line that counts them by kind, exit code 1 when there is one:

  - an item lacks Release, Stage, Order, Next step or Component ("Missing <fields>: <title>");
  - one Order is held twice in a stage, and an item waits on an open item of a later stage: these two sentences are
    tools\items.ps1 Get-OrderFaults's own, never a copy of its checks;
  - its "Where it is written" names no spec id that tools\show.ps1 -Spec finds (an id that is not defined where show.ps1's one
    table of prefixes puts it, or in a SPEC.md under docs for a prefix not in the table, is not asked of show.ps1,
    which could not find it; the first id found ends the asking for that item); for
    the component development-tools a path in the repository that exists does as well;
  - its Notes hold no "Done when:" with words after it;
  - a sentence of a markdown file under docs that says "decided and not built" or "decided, not built" (the
    generated pages, tools\pages.ps1 -Written, passed over; a line inside a code fence too) stands under a spec id or
    heading that no open item's "Where it is written" names. What it stands under: the spec id of the bullet, table
    row or heading that defines one around it, and the headings above it but the file's title. An open item of any
    release names it with the spec id, or with the file's path followed, before the next path, by the heading's words
    or "section <its number>"; a sentence under no heading but the title is named by the file's path. One line for
    each file and what it stands under, at its first such line.

Before those, -Check prints a line to act on, which is no fault (it is not counted and changes no exit code), for
each open item of any release whose Waits on names an item that is done ("Wait over"), and for each whose Waits on
names an open item that itself waits on a done one ("Chain left behind"), with both titles.

-Gate <stage> (an option of the Stage field, or its first word: 3.a) says whether a stage may close, one line a
fault, exit code 1 when there is one: an item of the stage still open (closed or given another stage, it passes);
tools\window-passes.ps1 -Check failing (it names the apps whose windows changed after their last recorded pass); a
commit whose item line names an item of the stage, whose change stands at a line that holds a security rule or an
outside call (the marker of tools\commit.ps1's step 3), without its line "Second reader:".

With no list beside the clone (GitHub's build) it says so and passes, under each switch. A list that does not read
is a fault (exit code 1); a usage error exit code 2. Nothing is written. The script stays ASCII.

.EXAMPLE
  .\tools\trace.ps1
  .\tools\trace.ps1 -Check
  .\tools\trace.ps1 -Gate 3.a

.ROLE
  Group: coordinator
  For: coordinator
  Why: the priorities list is beside the checkout, and the order of the stages is the coordinator's to keep
  Example: .\tools\trace.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check, [string]$Gate = '', [string]$Lists = '')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')
. (Join-Path $PSScriptRoot 'siblings.ps1')
. (Join-Path $PSScriptRoot 'items.ps1')

if ($Check -and $Gate) { Write-Host 'trace: give -Check or -Gate <stage>, not both.'; exit 2 }

$listFolder = $Lists
if ($listFolder) {
    # From PowerShell's current folder, which .NET's own may not be.
    if (-not [IO.Path]::IsPathRooted($listFolder)) { $listFolder = Join-Path (Get-Location).ProviderPath $listFolder }
    $listFolder = [IO.Path]::GetFullPath($listFolder)
} else {
    $listFolder = Join-Path (Get-BesideFolder 'axkit-management') 'priorities'
}
if (-not (Test-Path -LiteralPath $listFolder -PathType Container)) {
    Write-Output 'trace: no priorities list beside the clone (..\axkit-management\priorities): nothing to trace, passed over.'
    exit 0
}
$config = Get-ListConfig $listFolder
if ($null -eq $config) {
    if (Test-EarlierList $listFolder) { Write-Output 'trace: the priorities list is in axTask''s earlier format; open it in axTask once to convert it.' }
    else { Write-Output 'trace: the priorities list''s list.json does not read as an axkit-list 2.' }
    exit 1
}

$every = @(Get-ListItems $listFolder)
$open = @($every | Where-Object { -not [bool](Get-ItemValue $_.Document 'Done') })
$stageField = Get-StageField $config
$stageNames = @(if ($null -ne $stageField) { @($stageField.options) | Where-Object { $null -ne $_ } | ForEach-Object { "$_" } })
$invariant = [Globalization.CultureInfo]::InvariantCulture

function Get-Text($Document, [string]$Name) { return (Get-PlainValue (Get-ItemValue $Document $Name)).Trim() }

# The five phases of 6 (docs/axKit/plan.md): 6.1 to 6.5, written with or without a last .0.
function Test-Traced($One) { return (Get-Text $One.Document 'Release') -match '^6\.[1-5](\.0)?$' }

$traced = @($open | Where-Object { Test-Traced $_ })

# The words after "Done when:" in the Notes, to the end of their line or of their dated entry; empty for none.
function Get-DoneWhen($Document) {
    $notes = Get-Text $Document 'Notes'
    $at = $notes.IndexOf('Done when:', [StringComparison]::OrdinalIgnoreCase)
    if ($at -lt 0) { return '' }
    $rest = $notes.Substring($at + 'Done when:'.Length)
    $end = [regex]::Match($rest, '\r?\n|\s\d{4}-\d{2}-\d{2}(?: \d{2}:\d{2})?: ')
    if ($end.Success) { $rest = $rest.Substring(0, $end.Index) }
    return $rest.Trim()
}

# The spec ids a text names, as written (AX-7.2, FR-2.10, TK-5a.1, B-10), each once, in their order.
$idPattern = '(?<![A-Za-z0-9-])[A-Z]{1,4}-\d+[a-z]?(?:\.\d+[a-z]?)*(?![A-Za-z0-9])'
function Get-SpecIds([string]$Text) {
    $seen = New-Object System.Collections.Generic.List[string]
    foreach ($found in [regex]::Matches($Text, $idPattern)) { if (-not $seen.Contains($found.Value)) { $seen.Add($found.Value) } }
    return [string[]]$seen.ToArray()
}

function Get-OrderNumber($Document) {
    $number = [decimal]0
    if ([decimal]::TryParse((Get-Text $Document 'Order'), [Globalization.NumberStyles]::Float, $invariant, [ref]$number)) { return $number }
    return $null
}

function Get-Cut([string]$Text, [int]$Most) {
    if ($Text.Length -le $Most) { return $Text }
    return $Text.Substring(0, $Most - 3) + '...'
}

# ---- Without a switch: the open items of 6, by stage ----
if (-not $Check -and -not $Gate) {
    $ranked = foreach ($one in $traced) {
        $rank = Get-StageRank $stageField $one.Document
        $place = if ($rank -ge 0) { $rank } else { 999 }
        $number = Get-OrderNumber $one.Document
        $orderKey = if ($null -eq $number) { '999999999.0000' } else { ($number + 100000000).ToString('000000000.0000', $invariant) }
        [pscustomobject]@{ Item = $one; Rank = $rank; Key = ('{0:D3}' -f $place) + "`t" + $orderKey + "`t" + $one.Title }
    }
    $sorted = @(Sort-Ordinal @($ranked) { $_.Key })
    Write-Output "The open items of 6.1 to 6.5, by stage ($($sorted.Count) open; printed by tools\trace.ps1, which changes nothing)."
    $lastRank = -2
    foreach ($entry in $sorted) {
        if ($entry.Rank -ne $lastRank) {
            $lastRank = $entry.Rank
            $count = @($sorted | Where-Object { $_.Rank -eq $entry.Rank }).Count
            $name = if ($entry.Rank -ge 0) { "Stage $($stageNames[$entry.Rank])" } else { 'No stage' }
            Write-Output ''
            Write-Output "$name ($count open)"
        }
        $document = $entry.Item.Document
        $order = Get-Text $document 'Order'
        if (-not $order) { $order = '-' }
        $ids = @(Get-SpecIds (Get-Text $document 'Where it is written'))
        $spec = if ($ids.Count -gt 0) { $ids -join ', ' } else { '(none named)' }
        $doneWhen = Get-DoneWhen $document
        if (-not $doneWhen) { $doneWhen = '(none)' }
        Write-Output "  $order. $($entry.Item.Title) [$(Get-Text $document 'Release')]"
        Write-Output "      Spec: $spec"
        Write-Output "      Done when: $(Get-Cut $doneWhen 240)"
    }
    exit 0
}

$faults = New-Object System.Collections.Generic.List[object]
function Add-Fault([string]$Kind, [string]$Line) { $faults.Add([pscustomobject]@{ Kind = $Kind; Line = $Line }) }

function Write-Faults([string]$Whole) {
    foreach ($fault in $faults) { Write-Output $fault.Line }
    if ($faults.Count -eq 0) {
        Write-Output "trace: $Whole"
        exit 0
    }
    $kinds = [ordered]@{}
    foreach ($fault in $faults) { $kinds[$fault.Kind] = 1 + [int]$kinds[$fault.Kind] }
    $counted = @($kinds.Keys | ForEach-Object { "$($kinds[$_]) $_" }) -join ', '
    Write-Output "trace: $($faults.Count) fault(s): $counted."
    exit 1
}

# ---- -Gate <stage>: whether a stage may close ----
if ($Gate) {
    $wanted = $Gate.Trim()
    $chosen = @($stageNames | Where-Object { $_ -ieq $wanted })
    if ($chosen.Count -eq 0) { $chosen = @($stageNames | Where-Object { $_.Split(' ')[0] -ieq $wanted }) }
    if ($chosen.Count -ne 1) {
        Write-Host "trace: '$wanted' names no one stage of the list; the stages: $($stageNames -join '; ')."
        exit 2
    }
    $stageName = $chosen[0]
    $stageRank = [array]::IndexOf([string[]]$stageNames, $stageName)

    # Every item of the stage closed or given another stage.
    foreach ($one in $open) {
        if ((Get-StageRank $stageField $one.Document) -eq $stageRank) { Add-Fault 'open in the stage' "Open in stage ${stageName}: $($one.Title)" }
    }

    # The windows changed are checked by their scripts.
    $powershell = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
    # A line the script writes on its error stream must not end this one under Stop (Windows PowerShell 5.1).
    $ErrorActionPreference = 'Continue'
    $passes = @(& $powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'window-passes.ps1') -Check 2>&1 | ForEach-Object { "$_" })
    $passesCode = $LASTEXITCODE
    $ErrorActionPreference = 'Stop'
    if ($passesCode -ne 0) {
        $said = @($passes | Where-Object { $_.Trim() })
        if ($said.Count -eq 0) { $said = @("it ended with $passesCode") }
        foreach ($line in $said) { Add-Fault 'window passes' "Window passes (tools\window-passes.ps1 -Check): $($line.Trim())" }
    }

    # Every commit of the stage's items at a security rule or an outside call names its second reader.
    $before = [Console]::OutputEncoding
    [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false)
    try {
        $ErrorActionPreference = 'Continue'
        $log = (& git -C $root log --format='%H%x1f%B%x1e' 2>$null) -join "`n"
        $ErrorActionPreference = 'Stop'
        $foundOf = @{}
        $marker = 'Security rule SR-\d+|Outside call, \w'
        foreach ($record in $log.Split([char]0x1e)) {
            $parts = $record.Split([char]0x1f)
            if ($parts.Count -lt 2) { continue }
            $sha = $parts[0].Trim()
            $message = $parts[1]
            $messageLines = @($message -split '\r?\n')
            $ofStage = $false
            foreach ($named in @(Get-CommitItemLines $messageLines)) {
                $key = $named.Words.ToLowerInvariant()
                if (-not $foundOf.ContainsKey($key)) {
                    $found = @(Find-ListItems $every $named.Words)
                    $foundOf[$key] = if ($found.Count -eq 1) { $found[0] } else { $null }
                }
                $item = $foundOf[$key]
                if ($null -ne $item -and (Get-StageRank $stageField $item.Document) -eq $stageRank) { $ofStage = $true }
            }
            if (-not $ofStage) { continue }
            if (@($messageLines | Where-Object { $_ -match '^\s*Second reader:\s*\S' }).Count -gt 0) { continue }
            $ErrorActionPreference = 'Continue'
            $diff = @(& git -C $root show --format= --no-color -U2 $sha 2>$null)
            $ErrorActionPreference = 'Stop'
            $near = @($diff | Where-Object { $_ -notmatch '^(\+\+\+|---) ' -and $_ -match "^[ +-].*($marker)" })
            if ($near.Count -gt 0) {
                $subject = "$($messageLines[0])".Trim()
                Add-Fault 'no second reader' "No line Second reader:, at a security rule or an outside call: $($sha.Substring(0, 8)) $subject"
            }
        }
    } finally {
        [Console]::OutputEncoding = $before
    }
    Write-Faults "stage $stageName may close: every item of it closed or moved, the window passes current, every commit at a security rule with its second reader."
}

# ---- -Check: every open item of 6 whole, every decided sentence tied to an item ----

# 1. The fields.
foreach ($one in $traced) {
    $missing = @('Release', 'Stage', 'Order', 'Next step', 'Component' | Where-Object { -not (Get-Text $one.Document $_) })
    if ($missing.Count -gt 0) { Add-Fault 'missing fields' "Missing $($missing -join ', '): $($one.Title)" }
}

# 2. The order of the work: Get-OrderFaults's own sentences of an Order twice in a stage and of a wait on a later stage.
foreach ($sentence in @(Get-OrderFaults $every $config $traced)) {
    if ($sentence.StartsWith('Order ')) { Add-Fault 'order twice' $sentence }
    elseif ($sentence.StartsWith('Waits on an open item of the later stage')) { Add-Fault 'waits on a later stage' $sentence }
}

# 3. Where it is written: a spec id that show.ps1 -Spec finds (development-tools: or a path that exists).
# The ids that start a line of a SPEC under docs (after a bullet, a heading's marks or a table's bar): an id that is
# none of them is defined nowhere, and show.ps1 is not asked; a narrowing, never a finding of its own.
$showScript = Join-Path $PSScriptRoot 'show.ps1'
$idBody = $idPattern.Substring('(?<![A-Za-z0-9-])'.Length)
$markdownStart = '(?m)^[ \t]*(?:[-*][ \t]+|#{1,6}[ \t]+|\|[ \t]*)\**(' + $idBody + ')'
function Add-StartsLine($Set, [string]$Text, [bool]$Json) {
    $pattern = $markdownStart
    if ($Json) { $pattern = '"id"\s*:\s*"(' + $idBody + ')"' }
    foreach ($found in [regex]::Matches($Text, $pattern)) { [void]$Set.Add($found.Groups[1].Value) }
}
# The prefixes whose ids are defined in one document other than a SPEC.md: show.ps1's own table, never a copy.
$prefixTable = @{}
foreach ($line in @(& $showScript -Prefixes -Repository $root)) {
    $parts = "$line".Split("`t")
    if ($parts.Count -eq 2) { $prefixTable[$parts[0]] = $parts[1] }
}
$specText = (@(Get-ChildItem -LiteralPath (Join-Path $root 'docs') -Recurse -Filter 'SPEC.md' -File) | ForEach-Object { [IO.File]::ReadAllText($_.FullName) }) -join "`n"
$startsLine = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
Add-StartsLine $startsLine $specText $false
foreach ($prefix in @($prefixTable.Keys)) {
    $set = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    $file = Join-Path $root $prefixTable[$prefix].Replace('/', '\')
    if (Test-Path -LiteralPath $file -PathType Leaf) { Add-StartsLine $set ([IO.File]::ReadAllText($file)) ($file -like '*.json') }
    $prefixTable[$prefix] = $set
}
$foundId = @{}
function Test-SpecFound([string]$Id) {
    if (-not $foundId.ContainsKey($Id)) {
        $defined = $startsLine
        $prefix = ($Id -split '-')[0]
        if ($prefixTable.ContainsKey($prefix)) { $defined = $prefixTable[$prefix] }
        if (-not $defined.Contains($Id)) {
            $foundId[$Id] = $false
        } else {
            $null = & $showScript -Spec $Id -Repository $root *>&1
            $foundId[$Id] = ($LASTEXITCODE -eq 0)
        }
    }
    return $foundId[$Id]
}

function Test-PathNamed([string]$Text) {
    foreach ($token in ($Text -split '[\s;,()''"]+')) {
        $path = $token.Trim().TrimEnd('.', ':')
        if (-not $path -or $path.Contains('..') -or $path.Contains(':') -or $path.StartsWith('/') -or $path.StartsWith('\')) { continue }
        if (-not ($path.Contains('/') -or $path.Contains('\') -or $path -match '\.[A-Za-z0-9]{1,5}$')) { continue }
        if (Test-Path -LiteralPath (Join-Path $root $path)) { return $true }
    }
    return $false
}

foreach ($one in $traced) {
    $where = Get-Text $one.Document 'Where it is written'
    $ids = @(Get-SpecIds $where)
    $hit = $false
    foreach ($id in $ids) { if (Test-SpecFound $id) { $hit = $true; break } }
    $tools = (Get-Text $one.Document 'Component') -ieq 'development-tools'
    if (-not $hit -and $tools) { $hit = Test-PathNamed $where }
    if ($hit) { continue }
    $named = if ($ids.Count -gt 0) { "names $($ids -join ', ')" } else { 'names no spec id' }
    $what = if ($tools) { 'no spec id that tools\show.ps1 -Spec finds and no path that exists' } else { 'no spec id that tools\show.ps1 -Spec finds' }
    Add-Fault 'no spec id' "Where it is written has $what ($named): $($one.Title)"
}

# 4. Done when.
foreach ($one in $traced) {
    if (-not (Get-DoneWhen $one.Document)) { Add-Fault 'no done when' "No Done when: in its Notes: $($one.Title)" }
}

# 5. Every decided sentence of the documents tied to an open item.
$openWhere = @($open | ForEach-Object { (Get-Text $_.Document 'Where it is written').Replace('\', '/') } | Where-Object { $_ })

function Test-IdNamed([string]$Id) {
    $pattern = '(?<![A-Za-z0-9-])' + [regex]::Escape($Id) + '(?![A-Za-z0-9]|\.[0-9])'
    foreach ($where in $openWhere) { if ($where -match $pattern) { return $true } }
    return $false
}

# Whether an open item names the file's path and, after it and before the next path, the heading's words or its
# section number; with no heading, the path alone.
function Test-HeadingNamed([string]$Path, $Heading) {
    foreach ($where in $openWhere) {
        $from = 0
        while (($at = $where.IndexOf($Path, $from, [StringComparison]::OrdinalIgnoreCase)) -ge 0) {
            $from = $at + $Path.Length
            if ($null -eq $Heading) { return $true }
            $rest = $where.Substring($from)
            $next = [regex]::Match($rest, '(?i)(?<![A-Za-z0-9])(?:docs|src|tools|tests)/')
            if ($next.Success) { $rest = $rest.Substring(0, $next.Index) }
            if ($Heading.Text.Length -ge 4 -and $rest.IndexOf($Heading.Text, [StringComparison]::OrdinalIgnoreCase) -ge 0) { return $true }
            if ($Heading.Number -and $rest -match ('(?i)\bsection\s+' + [regex]::Escape($Heading.Number) + '(?![0-9A-Za-z]|\.[0-9])')) { return $true }
        }
    }
    return $false
}

$generated = @(& (Join-Path $PSScriptRoot 'pages.ps1') -Written | ForEach-Object { '^' + ([regex]::Escape("$_") -replace '\\\*', '[^/]+') + '$' })
$decided = '(?i)\bdecided,?\s+(?:and\s+)?not\s+built\b'
$definition = '^(\s*)(?:([-*]\s+)|(\|\s*))\**(' + $idPattern.Substring('(?<![A-Za-z0-9-])'.Length) + ')'
$documents = @(Sort-Ordinal @(Get-ChildItem -LiteralPath (Join-Path $root 'docs') -Recurse -Filter '*.md' -File) { $_.FullName })
foreach ($file in $documents) {
    $path = $file.FullName.Substring($root.Length).TrimStart('\').Replace('\', '/')
    if (@($generated | Where-Object { $path -match $_ }).Count -gt 0) { continue }
    $text = [IO.File]::ReadAllLines($file.FullName, [Text.Encoding]::UTF8)
    if (-not ($text -match $decided)) { continue }
    $headings = New-Object System.Collections.Generic.List[object]
    $span = $null
    $fence = $false
    $said = @{}
    for ($n = 0; $n -lt $text.Count; $n++) {
        $line = $text[$n]
        if ($line -match '^\s*```') { $fence = -not $fence; continue }
        if ($fence) { continue }
        if ($line -match '^(#{1,6})\s+(.*)$') {
            $level = $Matches[1].Length
            $title = ($Matches[2] -replace '[*`]', '').Trim()
            while ($headings.Count -gt 0 -and $headings[$headings.Count - 1].Level -ge $level) { $headings.RemoveAt($headings.Count - 1) }
            $number = ''
            $headingId = ''
            if ($title -match ('^' + $idPattern.Substring('(?<![A-Za-z0-9-])'.Length))) { $headingId = $Matches[0] }
            elseif ($title -match '^(\d+[a-z]?(?:\.\d+[a-z]?)*)\.?\s+(.*)$') { $number = $Matches[1]; $title = $Matches[2].Trim() }
            $headings.Add([pscustomobject]@{ Level = $level; Text = $title.TrimEnd(':').Trim(); Number = $number; Id = $headingId })
            $span = $null
        } elseif ($line -match $definition) {
            $span = [pscustomobject]@{ Id = $Matches[4]; Indent = $Matches[1].Length; Row = [bool]$Matches[3]; At = $n }
        } elseif ($null -ne $span) {
            if ($span.Row) { $span = $null }
            elseif ($line.Trim() -and ($line.Length - $line.TrimStart().Length) -le $span.Indent) { $span = $null }
        }
        if ($line -notmatch $decided) { continue }

        # What the sentence stands under, and whether an open item names any of it.
        $under = @($headings | Where-Object { $_.Level -gt 1 })
        $key = $path
        $named = $false
        if ($null -ne $span) { $key = $span.Id; $named = Test-IdNamed $span.Id }
        elseif ($under.Count -gt 0) { $deepest = $under[$under.Count - 1]; $key = if ($deepest.Id) { $deepest.Id } else { $deepest.Text } }
        foreach ($heading in $under) {
            if ($named) { break }
            if ($heading.Id) { $named = Test-IdNamed $heading.Id }
            if (-not $named) { $named = Test-HeadingNamed $path $heading }
        }
        if (-not $named -and $under.Count -eq 0 -and $null -eq $span) { $named = Test-HeadingNamed $path $null }
        if ($named -or $said.ContainsKey($key)) { continue }
        $said[$key] = $true
        Add-Fault 'decided sentence tied to no item' "Decided and not built, named by no open item's Where it is written: ${path}:$($n + 1), under $(Get-Cut $key 90)"
    }
}

# 6. Waits left standing, over every open item of any release: a line to act on, never a fault. An item that is not
# there is none; a link that names nothing is Resolve-ItemLink's $null.
function Get-Awaited($One) {
    $target = Resolve-ItemLink $One.File (Get-ItemValue $One.Document 'Waits on')
    if (-not $target) { return $null }
    return $every | Where-Object { $_.File -ieq $target } | Select-Object -First 1
}
foreach ($one in $open) {
    $awaited = Get-Awaited $one
    if ($null -eq $awaited) { continue }
    if ([bool](Get-ItemValue $awaited.Document 'Done')) {
        Write-Output "Wait over, empty its Waits on: '$($one.Title)' waits on '$($awaited.Title)', which is done."
        continue
    }
    $further = Get-Awaited $awaited
    if ($null -ne $further -and [bool](Get-ItemValue $further.Document 'Done')) {
        Write-Output "Chain left behind: '$($one.Title)' waits on '$($awaited.Title)', which waits on a done item."
    }
}

Write-Faults "the $($traced.Count) open items of 6.1 to 6.5 are whole, and every decided sentence of the documents is named by an open item."
