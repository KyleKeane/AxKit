<#
.SYNOPSIS
Searches the register of decisions (who decided what, when and why, and where it is held), adds a decision to it, or
checks it (-Check).

.DESCRIPTION
The register is spec\decisions.json, one row a line. It is searched before a question goes to the maintainer and before
a choice is made (docs\axKit\working-process.md section 3), so that nothing is asked twice. The tables and pages are the
canon: a decision that one of them carries has a link to the place and no answer of its own. It serves the rule
"procedure" of docs\axKit\rules.json.

The search: .\tools\decisions.ps1 <words>. Words are compared by their stems (deletes, deleting), and the words of one
group of tools\decision-words.json are one word; a word with a sign in it (Ctrl+L) is looked for as it is written. First
the rows that hold every word: the approved, the newest first, then the candidates, under "Not decided, ask or choose:".
Then, under "Near:", at most ten that hold a good part of the words, the rarer the words the higher. A replaced row
leads to the one that stands. A row with a link prints the place's own words, read from the file at that moment.

  -Area <words>, -State <approved|candidate|replaced>, -Tag <tag>[,<tag>]    narrow it, with words or alone
  -Tags                     the closed list of tags, each with the count of its rows
  -Id D-n                   one row whole, with its related rows
  -Unheld [-Weight high]    the approved rows no place holds yet, by home
  -Count                    the counts by state and by home
  -Old <words>              the old code and documents in git, 30 lines at most: text, not a decision

Adding and changing, by the coordinator in the main checkout alone: in a linked worktree these refuse, and a builder
writes the decision into its report. An id is given from "next" and never used again, no row is deleted, and what the
check refuses is not written:

  -Add -Topic <short-name> -Area <part> -Tag <tag>[,<tag>] -Question <text> -Answer <text, 200 characters at most>
       -Why <text> -Whose <maintainer|assistant|program> -Basis <said|approved-whole|told|implied>
       -Date <yyyy-mm-dd> -Home <kind of place> [-Weight <high|normal|low>] [-Where <the place that holds it>]
       [-Replaces D-n] [-Beside D-n -BesideWhy <words>]; -Link <place>[,<place>] in place of -Answer
  -Add -EntryFile <file.json>     the same from a file: one object or a list, with the members of the options in small
                                  letters, and beside as a list of { "id", "why" }
  -Held D-n -Where <place>        the place that holds a decision, once it does
  -Retag D-n -Tag <tag>[,<tag>]   other tags for a row
  -Link D-n -To <place>[,<place>] the places that hold the answer, which is emptied
  -LinksFile <file.jsonl>         the same for many, a line each, { "id": "D-7", "link": ["KeyTable:Undo"] }, all or none
  -Unlink D-n -Answer <text>      an answer again, only once no place of the link is there any more
  -Confirm D-n[,D-n] [-Date <yyyy-mm-dd>]    the maintainer confirmed these candidates as they stand, all or none: they
                                  are approved, said on that day (today without it), and keep who proposed them
  -Begin <file>                   the first copy of the register, checked and put in place while none is there

A place is KeyTable:Undo (a table of the contracts and the id of a row), rules.json:one-window (a JSON table and an id)
or pieces.md#The dialog (a page and its heading), the last two under docs\axKit. A home is rule, security-rule, risk,
procedure, plan, measurement, all-apps, none, or app:, contract: or piece: with a name. What the maintainer decided is
approved and needs its date; the rest is a candidate, and a candidate replaces no approved row.

-Add prints the rows most like the new one (three at most, each at least a quarter alike), writes nothing and ends with
2, until the call says for each what it is: -Replaces, the new one wins; or -Beside, both hold, and why.

-Check, one of the quick checks (tools\pages.ps1), prints a line for each fault of the members, values, tags, ids and
links, with the row and what to do, and for anything private (never printed). And no row changes in silence: against the
committed file, at HEAD and at the commit HEAD shares with origin/main, no row is gone, no id used again, and of a row
only state, replacedBy, held, where, home, weight, related, beside, tags and link differ, the answer only where a link
came or its place went, and basis and date only where a candidate was confirmed. Exit code 1 on a fault, 2 when the call is wrong or near rows are not answered for.

-File is another register (the tests' own), -OldCommit and -OldChatCommit the commits -Old reads. The script stays ASCII.

.EXAMPLE
  .\tools\decisions.ps1 double enter
  .\tools\decisions.ps1 -Unheld -Weight high
  .\tools\decisions.ps1 -Link D-7 -To AlertTable:Request

.ROLE
  Group: find
  For: builder, coordinator
  Example: .\tools\decisions.ps1 double enter
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [Parameter(ValueFromRemainingArguments = $true)][string[]]$Words = @(),
    [string]$Id = '',
    [string]$Area = '',
    [string]$State = '',
    [string[]]$Tag = @(),
    [switch]$Tags,
    [switch]$Unheld,
    [string]$Weight = '',
    [switch]$Count,
    [switch]$Old,
    [switch]$Check,
    [switch]$Add,
    [string]$Topic = '',
    [string]$Question = '',
    [string]$Answer = '',
    [string]$Why = '',
    [string]$Whose = '',
    [string]$Basis = '',
    [string]$Date = '',
    # $Home is a variable of PowerShell's own that nothing may set, so the parameter has another name behind it.
    [Alias('Home')][string]$HomeKind = '',
    [string[]]$Replaces = @(),
    [string[]]$Beside = @(),
    [string]$BesideWhy = '',
    [string]$EntryFile = '',
    [string]$Retag = '',
    [string[]]$Link = @(),
    [string[]]$To = @(),
    [string]$LinksFile = '',
    [string]$Unlink = '',
    [string[]]$Confirm = @(),
    [string]$Begin = '',
    [string]$Held = '',
    [string]$Where = '',
    [string]$File = '',
    [string]$OldCommit = '3a44e053',
    [string]$OldChatCommit = '70c3665c'
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ordinal.ps1')

$registerName = 'spec/decisions.json'
$registerPath = Join-Path (Split-Path -Parent $PSScriptRoot) 'spec\decisions.json'
if ($File) {
    $registerPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($File)
    $registerName = Split-Path -Leaf $registerPath
}
$registerFolder = Split-Path -Parent $registerPath

# Where the places lie that hold an answer, from the folder above the register's, each kind by the form of its link.
$placeRoot = Split-Path -Parent $registerFolder
$placeKinds = @(
    @{ Form = '^([A-Z][A-Za-z]+):([A-Za-z][A-Za-z0-9]*)$'; Folder = 'src/AxKit.Core/Contracts'; Ending = '.cs'; Kind = 'table' }
    @{ Form = '^([A-Za-z0-9][A-Za-z0-9/-]*\.json):(\S.*)$'; Folder = 'docs/axKit'; Ending = ''; Kind = 'json' }
    @{ Form = '^([A-Za-z0-9][A-Za-z0-9/-]*\.md)#(\S.*)$'; Folder = 'docs/axKit'; Ending = ''; Kind = 'page' }
)

$members = 'id', 'topic', 'area', 'tags', 'question', 'answer', 'link', 'why', 'state', 'whose', 'basis', 'date', 'home', 'held', 'where', 'weight', 'related', 'replacedBy'
$lists = 'related', 'tags', 'link'
# Only a row that was added beside another has this one, after the rest.
$besideMember = 'beside'
# What may differ in a row that is committed.
$mayDiffer = 'state', 'replacedBy', 'held', 'where', 'home', 'weight', 'related', 'beside', 'tags', 'link'
$known = [ordered]@{
    'state' = @('approved', 'candidate', 'replaced')
    'whose' = @('maintainer', 'assistant', 'program')
    'basis' = @('said', 'approved-whole', 'told', 'implied')
    'held' = @('yes', 'part', 'no', 'not checked')
    'weight' = @('high', 'normal', 'low')
}
$homeForm = '^((rule|security-rule|risk|procedure|plan|measurement|all-apps|none)|(app|contract|piece):\S.*)$'
$longestAnswer = 200
$mostOldHits = 30
# The longest why and place the search prints; -Id prints them whole.
$longestPart = 160
# The longest row of a place it prints.
$longestPlace = 300
$deadLink = 'and no such row or heading is there'
# The near rows of a search: at most so many, each with at least this part of the weight of the words.
$mostNear = 10
$nearPart = 0.4
# The near rows -Add asks about, chosen by measuring the register of 2027-01-01: of its 11 replaced rows, 8 find the row
# that replaced them among these three; a longer list found no more of them, and a higher bound fewer.
$mostLike = 3
$leastLike = 0.25
$tagCounts = 1.25
$mostTags = 5

# An e-mail address, a path into a Windows account, a token or a private key (PrivacyTests holds the same of every file).
$private = New-Object System.Text.RegularExpressions.Regex(('[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}' +
    '|(?i:(?:[A-Z]:|/mnt/[A-Z]|/[A-Z])(?:\\{1,2}|/)Users(?:\\{1,2}|/))(?!<user>)[^\\/\s"]+' +
    '|\bgh[pousr]_[A-Za-z0-9]{20,}|\bgithub_pat_[A-Za-z0-9_]{20,}|\bsk-[A-Za-z0-9_-]{20,}|-----BEGIN [A-Z ]*PRIVATE KEY'))

function Stop-Usage([string]$Said) {
    Write-Host "decisions: $Said"
    exit 2
}

# The number of an id, or -1 for what is no id.
function Get-Number([string]$RowId) {
    $found = [regex]::Match($RowId, '^D-([1-9][0-9]{0,8})$')
    if ($found.Success) { return [int]$found.Groups[1].Value }
    return -1
}

# An id as a user types it (d-7, 7) as the register writes it.
function Get-IdGiven([string]$Given) {
    $id = $Given.Trim().ToUpperInvariant()
    if ($id -match '^[0-9]+$') { $id = "D-$id" }
    return $id
}

# Git run in the register's folder: its exit code and what it printed, read as UTF-8 whatever the console's own is.
function Invoke-Git([string[]]$Arguments, [string]$In = $registerFolder) {
    $start = New-Object Diagnostics.ProcessStartInfo('git')
    $start.Arguments = (@('-C', $In, '-c', 'core.quotepath=false') + $Arguments | ForEach-Object { '"' + $_.Replace('"', '\"') + '"' }) -join ' '
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    $start.StandardOutputEncoding = New-Object Text.UTF8Encoding($false)
    $process = [Diagnostics.Process]::Start($start)
    $errors = $process.StandardError.ReadToEndAsync()
    $printed = $process.StandardOutput.ReadToEnd()
    $process.WaitForExit()
    [void]$errors.Result
    return [pscustomobject]@{ Code = $process.ExitCode; Text = $printed }
}

# ---- reading, once ----
$readPath = $registerPath
if ($Begin) {
    # The first copy is read from the file given, and everything below holds it as it holds the register.
    if (Test-Path -LiteralPath $registerPath) { Write-Host "decisions: $registerName is there already: -Begin is for the first copy alone."; Write-Host 'decisions: refused, nothing was written.'; exit 1 }
    $readPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Begin)
}
if (-not (Test-Path -LiteralPath $readPath -PathType Leaf)) { Write-Host "decisions: $(if ($Begin) { $Begin } else { $registerName }) is not there."; exit 1 }
$text = [IO.File]::ReadAllText($readPath, [Text.Encoding]::UTF8)
$eol = if ($text.Contains("`r`n")) { "`r`n" } else { "`n" }
$lines = New-Object System.Collections.Generic.List[string]
foreach ($one in $text.Split([char]10)) { $lines.Add($one.TrimEnd([char]13)) }

# The line each row stands on, by its id as the line says it.
$rowStart = New-Object System.Text.RegularExpressions.Regex('^\s*\{\s*"id"\s*:\s*"([^"]*)"')
function Get-LineId([string]$Line) {
    $found = $rowStart.Match($Line)
    if ($found.Success) { return $found.Groups[1].Value }
    return ''
}

$register = $null
try { $register = $text | ConvertFrom-Json } catch { $register = $null }
if ($null -eq $register) {
    # A row is a line, so the row that does not parse can be named.
    $broken = @(for ($index = 0; $index -lt $lines.Count; $index++) {
        if (-not $lines[$index].TrimStart().StartsWith('{"')) { continue }
        try { [void]($lines[$index].Trim().TrimEnd(',') | ConvertFrom-Json) }
        catch {
            $named = Get-LineId $lines[$index]
            if (-not $named) { $named = 'A row without an id' }
            "$named (line $($index + 1)) does not parse as JSON: look for a missing quote, comma or brace, and mend that line."
        }
    })
    if ($broken.Count -eq 0) { $broken = @("$registerName does not parse as JSON, though each row does: look at the comma at each row's end and at the first and last lines.") }
    $broken | ForEach-Object { Write-Host "decisions: $_" }
    exit 1
}
$rows = @($register.decisions | Where-Object { $null -ne $_ })
$byId = New-Object 'System.Collections.Generic.Dictionary[string,object]' ([StringComparer]::Ordinal)
foreach ($row in $rows) { if ($row.id -is [string] -and -not $byId.ContainsKey($row.id)) { $byId[$row.id] = $row } }
# The closed list of tags, each with its words.
$tagWords = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
foreach ($one in $register.tags) { $tagWords["$($one.tag)"] = "$($one.words)" }

# The row that stands at the end of a replaced one's chain; a circle ends where it began.
function Get-Standing($Row) {
    $seen = @{}
    $at = $Row
    while ($at.state -eq 'replaced' -and "$($at.replacedBy)" -and $byId.ContainsKey("$($at.replacedBy)") -and -not $seen.ContainsKey($at.id)) {
        $seen[$at.id] = $true
        $at = $byId[$at.replacedBy]
    }
    return $at
}

# ---- the places that hold an answer ----
# The rows of a file by id, or the first lines under its headings, read once; $null where the file is not there.
$placeFiles = @{}
function Read-PlaceFile($PlaceKind, [string]$Name) {
    $at = "$($PlaceKind.Folder)/$Name$($PlaceKind.Ending)"
    if ($placeFiles.ContainsKey($at)) { return $placeFiles[$at] }
    $path = Join-Path $placeRoot $at
    $of = $null
    if (Test-Path -LiteralPath $path -PathType Leaf) {
        $of = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
        $source = [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8)
        if ($PlaceKind.Kind -ceq 'table') {
            # A row begins with new( and its id, and ends where the next begins or the list closes; notes are left out.
            foreach ($found in [regex]::Matches($source, '(?ms)^[ \t]+(new\((?:\w+\.)?(\w+)[,)].*?)(?=^[ \t]+new\(|^[ \t]*\]|\z)')) {
                $row = [regex]::Replace([regex]::Replace($found.Groups[1].Value, '(?m)^\s*//.*$', ''), '\s+', ' ').Trim().TrimEnd(',')
                $rowId = $found.Groups[2].Value
                if ($of.ContainsKey($rowId)) { $of[$rowId] += "; $row" } else { $of[$rowId] = $row }
            }
        } elseif ($PlaceKind.Kind -ceq 'json') {
            $table = $null
            try { $table = $source | ConvertFrom-Json } catch { Write-Host "decisions: $at does not parse as JSON, so no row of it is read." }
            foreach ($list in @($table) + @($table.PSObject.Properties | ForEach-Object { $_.Value })) {
                foreach ($row in @($list)) {
                    if ($row -isnot [Management.Automation.PSCustomObject] -or -not $row.id) { continue }
                    $of["$($row.id)"] = @($row.PSObject.Properties | Where-Object { $_.Name -cne 'id' -and ($_.Value -is [string] -or $_.Value -is [ValueType]) } | ForEach-Object { "$($_.Name): $($_.Value)" }) -join '; '
                }
            }
        } else {
            $heading = ''
            foreach ($line in $source.Split([char]10)) {
                $line = $line.Trim()
                if ($line -match '^#+\s+(.+)$') { $heading = $Matches[1]; if (-not $of.ContainsKey($heading)) { $of[$heading] = '' } }
                elseif ($heading -and $line -and -not $of[$heading]) { $of[$heading] = $line }
            }
        }
    }
    $placeFiles[$at] = $of
    return $of
}

# A link as what it leads to: the file's name, the id or heading, and the words there; $null where nothing is there.
function Get-Place([string]$Given) {
    foreach ($placeKind in $placeKinds) {
        $found = [regex]::Match($Given, $placeKind.Form)
        if (-not $found.Success) { continue }
        $name = $found.Groups[1].Value
        $wantedRow = $found.Groups[2].Value
        $of = Read-PlaceFile $placeKind $name
        if ($null -eq $of -or -not $of.ContainsKey($wantedRow)) { return $null }
        return [pscustomobject]@{ Name = $name; Row = $wantedRow; Said = $of[$wantedRow] }
    }
    return $null
}
function Get-Links($Row) { return @(foreach ($one in $Row.link) { if ($one) { $one } }) }

# What the places of a row say, a line each.
function Get-PlaceLines($Row) {
    return @(foreach ($one in (Get-Links $Row)) {
        $place = Get-Place $one
        if ($null -eq $place) { "$one is not there any more: -Check says what to do." }
        else { "In $($place.Name), $($place.Row): $(Get-Cut $place.Said $longestPlace)" }
    })
}

# The answer of a row: its own, or the words of its places.
function Get-Said($Row) { if ("$($Row.answer)") { return "$($Row.answer)" } else { return (Get-PlaceLines $Row) -join ' ' } }

# What the words of an answer are looked for in: of a linked row its places, a name in one word taken apart too
# (ProgramMusic), and its why, which makes it near in place of the answer it has not.
function Get-AnswerText($Row) {
    if ($Row.answer) { return $Row.answer }
    $links = @(Get-Links $Row)
    $words = @($Row.why) + @(foreach ($one in $links) { $one; $place = Get-Place $one; if ($null -ne $place) { $place.Said } }) -join ' '
    return "$words $([regex]::Replace($words, '(?<=[a-z])(?=[A-Z])', ' '))"
}

# The places of one text with commas, or of a list. A heading may hold a comma, so only one before a place parts them.
function Get-PlacesGiven($Given) { return @($Given | ForEach-Object { [regex]::Split("$_", ',\s*(?=[A-Za-z0-9/-]+(?:\.json|\.md)?[:#]\S)') } | ForEach-Object { $_.Trim() } | Where-Object { $_ } | Select-Object -Unique) }

# ---- words and their stems ----
# A word without its ending, so that deletes, deleted, deleting and deletion are one.
function Get-Stem([string]$Word) {
    if ($Word.Length -lt 4 -or $Word -match '[0-9]') { return $Word }
    $stem = $Word
    if ($stem.EndsWith('ies')) { $stem = $stem.Substring(0, $stem.Length - 3) + 'y' }
    elseif ($stem -match '(s|x|z|ch|sh)es$') { $stem = $stem.Substring(0, $stem.Length - 2) }
    elseif ($stem -match '[^su]s$') { $stem = $stem.Substring(0, $stem.Length - 1) }
    if ($stem -match '^(.*[aeiouy].*)(ing|ed|ion)$' -and $Matches[1].Length -ge 3 -and -not $stem.EndsWith('eed')) {
        $stem = $Matches[1]
        if ($stem -match '([bdfgmnprt])\1$') { $stem = $stem.Substring(0, $stem.Length - 1) }
    }
    # A word of three letters is left whole above, so its plural is too: key, keys.
    if ($stem.Length -lt 4) { return $stem }
    if ($stem.EndsWith('e')) { return $stem.Substring(0, $stem.Length - 1) }
    if ($stem.EndsWith('y')) { return $stem.Substring(0, $stem.Length - 1) + 'i' }
    return $stem
}

# The words file as tables: a stem to the stem of its group's first word, that stem to the two letters each word of
# the group begins with, and the words passed over.
$groupOf = @{}
$groupStarts = @{}
$passedOver = @{}
$wordFaults = @()
try { $wordTable = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'decision-words.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json }
catch { Write-Host 'decisions: tools/decision-words.json is not there or does not parse as JSON.'; exit 1 }
foreach ($group in $wordTable.same) {
    $name = Get-Stem $group[0]
    $groupStarts[$name] = @($group | ForEach-Object { $_.Substring(0, 2) })
    foreach ($word in $group) {
        $stem = Get-Stem $word
        if ($groupOf.ContainsKey($stem) -and $groupOf[$stem] -cne $name) { $wordFaults += "tools/decision-words.json has the word '$word' in two groups: leave it in one." }
        $groupOf[$stem] = $name
    }
}
foreach ($word in $wordTable.passedOver) { $passedOver[$word] = $true }

# A word as the search compares it, worked out once; '' for a word passed over. For a search the stems of a few words
# are enough: a word that begins like none of those asked for ($startsAsked, two letters each) can be none of them.
$comparedAs = @{}
$startsAsked = $null
function Get-Compared([string]$Word) {
    $as = ''
    if ($Word.Length -ge 2 -and -not $passedOver.ContainsKey($Word) -and ($null -eq $startsAsked -or $startsAsked.ContainsKey($Word.Substring(0, 2)))) {
        $as = Get-Stem $Word
        if ($groupOf.ContainsKey($as)) { $as = $groupOf[$as] }
    }
    $comparedAs[$Word] = $as
    return $as
}

# The words of a row, or of the words asked for, as they are compared, each with what it counts: 2 in the topic and the
# question, which say what the row is about; 1 in the answer; 0 in the area and the why, where it is found and makes no
# row near.
$betweenWords = New-Object System.Text.RegularExpressions.Regex('[^a-z0-9]+')
function Get-WordCounts([string]$About, [string]$Answered, [string]$Rest) {
    $counts = @{}
    $counted = 2
    foreach ($part in $About, $Answered, $Rest) {
        foreach ($word in $betweenWords.Split($part.ToLowerInvariant())) {
            $as = $comparedAs[$word]
            if ($null -eq $as) { $as = Get-Compared $word }
            if ($as -and $null -eq $counts[$as]) { $counts[$as] = $counted }
        }
        $counted--
    }
    return $counts
}
function Get-RowCounts($Row) { return Get-WordCounts "$($Row.topic) $($Row.question)" (Get-AnswerText $Row) "$($Row.area) $($Row.why)" }

# Every row with its counted words, and how many rows hold each word where it counts.
$rowWords = @{}
$rowsWith = @{}
function Read-RowWords {
    foreach ($row in $rows) {
        $counts = Get-RowCounts $row
        $rowWords[$row.id] = $counts
        foreach ($word in $counts.Keys) { if ($counts[$word]) { $rowsWith[$word] = 1 + $rowsWith[$word] } }
    }
}

# What a word weighs: the fewer rows hold it, the more.
function Get-WordWeight([string]$Word) { return [Math]::Log(($rows.Count + 1) / [Math]::Max(1, [int]$rowsWith[$Word])) }

# Those of the highest score first, the later id before the earlier on a tie.
function Get-Best($Scored) {
    $sorted = @(Sort-Ordinal @($Scored) { "{0:0000000.000000}`t{1:D9}" -f $_.Score, (Get-Number $_.Row.id) })
    [Array]::Reverse($sorted)
    return $sorted
}

# What a word weighs between two decisions: the name of an app of axKit nothing, since it makes every row of that app
# alike; the tags say the app.
function Get-LikeWeight([string]$Word) { if ($Word.StartsWith('ax')) { return 0.0 } else { return Get-WordWeight $Word } }

# The rows most like a new one: shared words by their weight over all the words of both, 1 for a row like itself. A
# replaced row stands for the one that replaced it, each of which is given once.
function Get-Like($Entry) {
    $mine = Get-RowCounts $Entry
    $weights = @{}
    $myLength = 0.0
    foreach ($word in $mine.Keys) { $weights[$word] = Get-LikeWeight $word; $myLength += $mine[$word] * $mine[$word] * $weights[$word] }
    $scored = @(foreach ($row in $rows) {
        $theirs = $rowWords[$row.id]
        $shared = 0.0
        foreach ($word in $mine.Keys) { if ($theirs[$word]) { $shared += $mine[$word] * $theirs[$word] * $weights[$word] } }
        if ($shared -eq 0) { continue }
        $length = 0.0
        foreach ($word in $theirs.Keys) {
            if ($null -eq $weights[$word]) { $weights[$word] = Get-LikeWeight $word }
            $length += $theirs[$word] * $theirs[$word] * $weights[$word]
        }
        $score = $shared / [Math]::Sqrt($length * $myLength)
        if ($score -lt $leastLike) { continue }
        # A shared tag moves a row up among the near ones; it makes none near by itself.
        if (@($row.tags | Where-Object { $_ -and $Entry.tags -ccontains $_ }).Count -gt 0) { $score *= $tagCounts }
        [pscustomobject]@{ Row = $row; Score = $score }
    })
    $shown = @{}
    return @(foreach ($one in @(Get-Best $scored)) {
        $end = Get-Standing $one.Row
        if ($shown.ContainsKey($end.id) -or $shown.Count -ge $mostLike) { continue }
        $shown[$end.id] = $true
        $end
    })
}

# ---- the check ----
# Every fault of the rows, a line each: the row, and what to do. $AllRows with $ById, and the number "next" gives.
function Get-Faults($AllRows, $ById, $Next) {
    $seen = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    $topics = @{}
    $namesKnown = ($members -join ' ') + ' '
    $place = 0
    foreach ($entry in $AllRows) {
        $place++
        $name = "$($entry.id)"
        $number = Get-Number $name
        if ($number -lt 0) { "Row $place has the id '$name': an id is D- and a number."; continue }
        if (-not $seen.Add($name)) { "$name stands twice: give the later row an id of its own, from next." }
        if ($number -ge $Next) { "$name is not below next, $($Next): an id is given from next, so set next above the highest id." }

        $hasBeside = $false
        $namesFound = ''
        foreach ($member in $entry.PSObject.Properties) {
            $namesFound += $member.Name + ' '
            if ($member.Name -ceq $besideMember) { $hasBeside = $true }
            elseif ($member.Value -isnot [string] -and $lists -cnotcontains $member.Name -and $members -ccontains $member.Name) { "$name has a '$($member.Name)' that is no text: write it in quotes." }
        }
        # Looked at one by one only where the names are not simply the known ones in their order: that is quicker.
        if ($namesFound -cne $namesKnown -and $namesFound -cne "$namesKnown$besideMember ") {
            $found = @($entry.PSObject.Properties.Name)
            foreach ($member in $found) { if ($members -cnotcontains $member -and $member -cne $besideMember) { "$name has the member '$member', which no row has: take it out." } }
            foreach ($member in $members) { if ($found -cnotcontains $member) { "$name has no '$member': add it, empty if there is nothing to say." } }
        }
        foreach ($member in 'topic', 'area', 'question') { if (-not "$($entry.$member)".Trim()) { "$name says no $($member): write it." } }
        if ($entry.link -isnot [Array]) { "$name has a link that is no list: write [] or a list of places." }
        $links = @(Get-Links $entry)
        if ($links.Count -eq 0 -and -not "$($entry.answer)".Trim()) { "$name says no answer and has no link: write one of them." }
        if ($links.Count -gt 0 -and "$($entry.answer)") { "$name has an answer beside its link: the answer stands at the link's place alone; empty it here." }
        foreach ($one in $links) { if ($null -eq (Get-Place "$one")) { "$name has the link '$one', $($deadLink): link the place that holds it now (-Link $name -To <place>)." } }
        if ("$($entry.answer)".Length -gt $longestAnswer) { "$name has an answer of $("$($entry.answer)".Length) characters: at most $longestAnswer; the rest belongs in why." }

        if ("$($entry.state)" -ceq 'ask') { "$name has the state ask: a question is no row; ask it, then add the answer." }
        elseif ($known['state'] -cnotcontains "$($entry.state)") { "$name has the state '$($entry.state)': a state is $($known['state'] -join ', ')." }
        foreach ($member in 'whose', 'basis', 'held', 'weight') {
            if ($known[$member] -cnotcontains "$($entry.$member)") { "$name has '$($entry.$member)' under $($member): it is $($known[$member] -join ', ')." }
        }
        if ("$($entry.home)" -cnotmatch $homeForm) { "$name has the home '$($entry.home)': a home is rule, security-rule, risk, procedure, plan, measurement, all-apps, none, or app:, contract: or piece: with a name." }
        $day = [DateTime]::MinValue
        if ("$($entry.date)" -and -not [DateTime]::TryParseExact("$($entry.date)", 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::None, [ref]$day)) { "$name has the date '$($entry.date)': write a day as 2027-01-31." }
        if ("$($entry.state)" -ceq 'approved') {
            if ("$($entry.whose)" -ceq 'program' -and "$($entry.basis)" -cne 'said') { "$name is approved and the program's: what the program does is a candidate until the maintainer confirms it." }
            if ($topics.ContainsKey("$($entry.topic)")) { "$name has the topic '$($entry.topic)' of $($topics["$($entry.topic)"]), and both are approved: one of them replaces the other, or is about something else and says so." }
            else { $topics["$($entry.topic)"] = $name }
        }

        if ($entry.related -isnot [Array]) { "$name has a related that is no list: write [] or a list of ids." }
        foreach ($other in @($entry.related)) {
            if ($null -eq $other) { continue }
            if (-not $ById.ContainsKey("$other")) { "$name names $other under related, and no row has that id: correct it or take it out." }
        }
        if ($entry.tags -isnot [Array]) { "$name has tags that are no list: write [] or a list of tags." }
        $ofRow = @{}
        $apps = 0
        foreach ($one in $entry.tags) {
            if ($null -eq $one) { continue }
            if (-not $tagWords.ContainsKey("$one")) { "$name has the tag '$one', which the list at the top does not have: -Tags prints the list." }
            $ofRow["$one"] = $true
            if ("$one".StartsWith('app:')) { $apps++ }
        }
        if ($ofRow.Count -gt $mostTags) { "$name has $($ofRow.Count) tags: at most $mostTags, the most telling first." }
        if ($apps -gt 1 -and $ofRow.ContainsKey('app:all')) { "$name has app:all and another app: a decision for every app has app:all alone." }
        if ($ofRow.Count -eq 0) { "$name has no tag: give it at least one of the list at the top." }
        if ($hasBeside) {
            if ($entry.beside -isnot [Array]) { "$name has a beside that is no list: write a list of an id and a why." }
            foreach ($other in @($entry.beside)) {
                if ($null -eq $other) { continue }
                if (-not "$($other.id)" -or -not $ById.ContainsKey("$($other.id)")) { "$name names '$($other.id)' under beside, and no row has that id: correct it or take it out." }
                elseif (-not "$($other.why)".Trim()) { "$name stands beside $($other.id) and does not say why both hold: write it." }
            }
        }

        $after = "$($entry.replacedBy)"
        if ("$($entry.state)" -ceq 'replaced' -and -not $after) { "$name is replaced and names no row that replaced it: write its id under replacedBy." }
        if ($after -and "$($entry.state)" -cne 'replaced') { "$name names $after under replacedBy and its state is $($entry.state): make the state replaced, or empty replacedBy." }
        if ($after -and -not $ById.ContainsKey($after)) { "$name names $after under replacedBy, and no row has that id: correct it." }
        elseif ($after) {
            $steps = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
            $at = $after
            while ($at -and $ById.ContainsKey($at) -and $at -cne $name -and $steps.Add($at)) { $at = "$($ById[$at].replacedBy)" }
            if ($at -ceq $name) { "$name is replaced in a circle that comes back to it: one row of the circle is the one that stands; empty its replacedBy." }
        }
    }
}

# The faults of the whole file: the words file, its top, its lines, what is private, then the rows.
function Get-FileFaults {
    $wordFaults
    foreach ($one in @($register.tags | Where-Object { $null -ne $_ })) {
        if ("$($one.tag)" -cnotmatch '^(app|piece|window|table|workflow|about):[a-z0-9]+(-[a-z0-9]+)*$') { "The list of tags has '$($one.tag)': a tag is app, piece, window, table, workflow or about, a colon, and a name in small letters with dashes." }
    }
    foreach ($member in 'about', 'next', 'tags', 'decisions') { if (@($register.PSObject.Properties.Name) -cnotcontains $member) { "$registerName has no '$member' at its top: put it back." } }
    $ofRows = @(foreach ($line in $lines) { if ($rowStart.IsMatch($line)) { $line } })
    if ($ofRows.Count -ne $rows.Count) { "$registerName has $($rows.Count) rows on $($ofRows.Count) lines: each row stands whole on one line of its own, its id first." }
    if ($private.IsMatch($text)) {
        for ($index = 0; $index -lt $lines.Count; $index++) {
            if (-not $private.IsMatch($lines[$index])) { continue }
            $named = Get-LineId $lines[$index]
            if (-not $named) { $named = $registerName }
            "$named (line $($index + 1)) holds an e-mail address, an account's path, a token or a key: take it out. It is not printed here."
        }
    }
    $next = 0
    if (-not [int]::TryParse("$($register.next)", [ref]$next)) { "$registerName has the next '$($register.next)': it is the number of the next id."; $next = [int]::MaxValue }
    Get-Faults $rows $byId $next
}

# The lines of the rows of a text, by id, without the comma at the end.
function Get-RowLines($From) {
    $of = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
    foreach ($line in $From) { $found = $rowStart.Match($line); if ($found.Success) { $of[$found.Groups[1].Value] = $line.Trim().TrimEnd(',') } }
    return , $of
}

# What changed since the committed file and may not: a line for each row. Only the rows whose line differs are read.
function Get-CommitFaults {
    $commits = @(foreach ($asked in @(, @('rev-parse', '--verify', '--quiet', 'HEAD')) + @(, @('merge-base', 'HEAD', 'origin/main'))) {
        $answered = Invoke-Git $asked
        if ($answered.Code -eq 0) { $answered.Text.Trim() }
    }) | Select-Object -Unique
    $nowLines = $null
    $leaf = Split-Path -Leaf $registerPath
    $said = @{}
    foreach ($commit in $commits) {
        $committed = Invoke-Git @('show', "${commit}:./$leaf")
        if ($committed.Code -ne 0 -or $committed.Text.Replace("`r`n", "`n") -ceq $text.Replace("`r`n", "`n")) { continue }
        $at = $commit.Substring(0, 8)
        if ($null -eq $nowLines) { $nowLines = Get-RowLines $lines }
        $wasLines = Get-RowLines $committed.Text.Split([char]10)
        $faults = @(
            $wasNext = [regex]::Match($committed.Text, '"next"\s*:\s*([0-9]+)')
            $firstFree = if ($wasNext.Success) { [int]$wasNext.Groups[1].Value } else { 0 }
            if ([long]"0$($register.next)" -lt $firstFree) { "$registerName has the next $($register.next), and it was $firstFree at $($at): it never goes back." }
            foreach ($wasId in $wasLines.Keys) {
                if (-not $nowLines.ContainsKey($wasId)) { "$wasId is gone, and it was there at $($at): put its line back; a row is replaced, never deleted."; continue }
                if ($nowLines[$wasId] -ceq $wasLines[$wasId]) { continue }
                $was = $null
                try { $was = $wasLines[$wasId] | ConvertFrom-Json } catch { continue }
                $now = $byId[$wasId]
                $changed = @($members | Where-Object { $mayDiffer -cnotcontains $_ -and "$($was.$_)" -cne "$($now.$_)" })
                # An answer goes where a link came in its place, and comes back once the places of the link went.
                $wasLinks = @(Get-Links $was)
                $nowLinks = @(Get-Links $now)
                $linked = $wasLinks.Count -eq 0 -and $nowLinks.Count -gt 0
                $unlinked = $wasLinks.Count -gt 0 -and $nowLinks.Count -eq 0 -and @($wasLinks | Where-Object { $null -ne (Get-Place $_) }).Count -eq 0
                if ($linked -or $unlinked) { $changed = @($changed | Where-Object { $_ -cne 'answer' }) }
                # A candidate the maintainer confirmed is approved in place, said on a day.
                $approvedNow = $was.state -ceq 'candidate' -and $now.state -ceq 'approved'
                $confirmed = $approvedNow -and $now.basis -ceq 'said' -and "$($now.date)"
                # One confirmed and then replaced before the commit keeps the day it was said on.
                $thenReplaced = $was.state -ceq 'candidate' -and $now.state -ceq 'replaced' -and $now.basis -ceq 'said' -and "$($now.date)"
                if ($confirmed -or $thenReplaced) { $changed = @($changed | Where-Object { 'basis', 'date' -cnotcontains $_ }) }
                if ($changed.Count -gt 0) { "$wasId has another $($changed -join ', ') than at $($at): put the words back; a mend is a new row that replaces it (-Add -Replaces $wasId)." }
                if ($was.state -ceq 'approved' -and $now.state -ceq 'candidate') { "$wasId was approved at $at and is a candidate: an approved row is replaced or stays." }
                if ($approvedNow -and -not $confirmed) { "$wasId was a candidate at $at and is approved without the maintainer's word: -Confirm $wasId says it, with its day." }
            }
            foreach ($nowId in $nowLines.Keys) {
                if ($wasLines.ContainsKey($nowId)) { continue }
                $now = $byId[$nowId]
                if ((Get-Number $nowId) -lt $firstFree) { "$nowId is new, and its id was given before $($at): an id is never used again; take the next one." }
                if ($now.state -ceq 'approved' -and (($now.whose -cne 'maintainer' -and $now.basis -cne 'said') -or -not "$($now.date)")) { "$nowId is new and approved: that is the maintainer's word alone, with its date; what the assistant chose is a candidate." }
            }
        )
        # A fault seen from both commits is said once.
        foreach ($fault in $faults) { $key = $fault.Replace($at, ''); if (-not $said.ContainsKey($key)) { $said[$key] = $true; $fault } }
    }
}

$approvedCount = 0; $candidateCount = 0; $replacedCount = 0
foreach ($row in $rows) { switch -CaseSensitive ("$($row.state)") { 'approved' { $approvedCount++ } 'candidate' { $candidateCount++ } 'replaced' { $replacedCount++ } } }
$countLine = "$($rows.Count) decisions: $approvedCount approved, $candidateCount candidates, $replacedCount replaced."

if ($Check) {
    $faults = @(Get-FileFaults) + @(Get-CommitFaults)
    if ($faults.Count -gt 0) {
        $faults | ForEach-Object { Write-Host "decisions: $_" }
        Write-Host "decisions: $($faults.Count) fault(s) in $registerName."
        exit 1
    }
    Write-Host "The register of decisions holds. $countLine"
    $waiting = @($rows | Where-Object { $_.state -ceq 'approved' -and $_.held -ceq 'yes' -and $_.home.StartsWith('contract:') -and @(Get-Links $_).Count -eq 0 }).Count
    if ($waiting -gt 0) { Write-Host "$waiting rows wait for their link." }
    exit 0
}

# ---- printing ----
function Get-Cut([string]$Said, [int]$Longest = $longestPart) {
    if ($Said.Length -le $Longest) { return $Said }
    $space = $Said.LastIndexOf(' ', $Longest - 1)
    if ($space -lt 1) { $space = $Longest }
    return $Said.Substring(0, $space).TrimEnd(' ', ',', ';', ':', '.') + '...'
}

# What a row replaces, the rows that name it, in the order of the file.
$replacedRows = @($rows | Where-Object { "$($_.replacedBy)" })
function Get-Before($Row) { return @($replacedRows | Where-Object { $_.replacedBy -ceq $Row.id }) }

function Get-Day($Row) { if ("$($Row.date)") { return "$($Row.date)" } else { return 'no date' } }

function Get-Who($Row) {
    $who = "The $($Row.whose)"
    if ($Row.basis -cne 'said') { $who += " ($($Row.basis))" }
    $who += ", $(Get-Day $Row)"
    # Every older row of the chain, not the last alone: a search may have hit any of them.
    $waiting = New-Object System.Collections.Generic.Queue[object]
    $seen = @{ $Row.id = $true }
    $waiting.Enqueue($Row)
    while ($waiting.Count -gt 0) {
        foreach ($older in @(Get-Before ($waiting.Dequeue()))) {
            if ($seen.ContainsKey($older.id)) { continue }
            $seen[$older.id] = $true
            $who += ", replaces $($older.id) of $(Get-Day $older)"
            $waiting.Enqueue($older)
        }
    }
    return "$who."
}

function Get-HeldLine($Row, [bool]$Whole) {
    $at = "$($Row.where)"
    if (-not $Whole) { $at = Get-Cut $at }
    switch -CaseSensitive ("$($Row.held)") {
        'yes' { if ($at) { return "Held: $at" } else { return 'Held, and the place is not named.' } }
        'part' { return "Held in part: $at" }
        'no' { if ($Whole -and $at) { return "Held nowhere yet. Home: $($Row.home). Read: $at" } else { return "Held nowhere yet. Home: $($Row.home)." } }
        default { return "Not checked where it is held. $at".TrimEnd() }
    }
}

function Write-Row($Row) {
    if (@(Get-Links $Row).Count -eq 0) { Write-Output "$($Row.id). $($Row.answer)" }
    else { Write-Output "$($Row.id). $($Row.question)"; Get-PlaceLines $Row }
    $second = Get-Who $Row
    if ("$($Row.why)") { $second += " Why: $(Get-Cut $Row.why)" }
    Write-Output $second
    Write-Output (Get-HeldLine $Row $false)
}

# The newest first; of one day, the later id first.
function Get-Newest($Some) {
    $sorted = @(Sort-Ordinal @($Some) { "{0,-10}`t{1:D9}" -f "$($_.date)", (Get-Number $_.id) })
    [Array]::Reverse($sorted)
    return $sorted
}

# The words given, in quotes or not, one by one.
function Get-Each([string[]]$Given) { return @(($Given -join ' ') -split '\s+' | Where-Object { $_ }) }

function Test-HoldsAll([string]$In, [string[]]$Each) {
    foreach ($word in $Each) { if ($In.IndexOf($word, [StringComparison]::OrdinalIgnoreCase) -lt 0) { return $false } }
    return $true
}

# ---- writing ----
function ConvertTo-Quoted([string]$Said) {
    $made = New-Object System.Text.StringBuilder
    [void]$made.Append('"')
    foreach ($letter in $Said.ToCharArray()) {
        if ($letter -eq '"' -or $letter -eq '\') { [void]$made.Append('\').Append($letter) }
        elseif ([int]$letter -lt 32) { [void]$made.Append(('\u{0:x4}' -f [int]$letter)) }
        else { [void]$made.Append($letter) }
    }
    return $made.Append('"').ToString()
}

# A row as its line, without the comma.
function ConvertTo-RowLine($Row) {
    $parts = @(foreach ($member in $members) {
        if ($lists -ccontains $member) { "`"$member`": [$((@($Row.$member | Where-Object { $_ } | ForEach-Object { ConvertTo-Quoted $_ })) -join ', ')]" }
        else { "`"$member`": $(ConvertTo-Quoted $Row.$member)" }
    })
    $stands = @($Row.beside | Where-Object { $_ } | ForEach-Object { '{"id": ' + (ConvertTo-Quoted $_.id) + ', "why": ' + (ConvertTo-Quoted $_.why) + '}' })
    if ($stands.Count -gt 0) { $parts += '"beside": [' + ($stands -join ', ') + ']' }
    return '    {' + ($parts -join ', ') + '}'
}

# The lines of rows that are there already, in place of those they have; the comma of each stays.
function Set-RowLines([string[]]$RowIds) {
    for ($index = 0; $index -lt $lines.Count; $index++) {
        $rowId = Get-LineId $lines[$index]
        if (-not $rowId -or $RowIds -cnotcontains $rowId) { continue }
        $comma = if ($lines[$index].TrimEnd().EndsWith(',')) { ',' } else { '' }
        $lines[$index] = (ConvertTo-RowLine $byId[$rowId]) + $comma
    }
}

function Save-Register { [IO.File]::WriteAllText($registerPath, ($lines -join $eol), (New-Object Text.UTF8Encoding($false))) }

# Rows changed in place are written when the check finds nothing in them; the dead link of another row waits for a call
# of its own.
function Save-Changed([string[]]$RowIds) {
    $wrong = @(Get-Faults $rows $byId ([int]$register.next) | Where-Object { -not $_.Contains($deadLink) -or $RowIds -ccontains $_.Substring(0, $_.IndexOf(' ')) })
    foreach ($rowId in $RowIds) { if ($private.IsMatch((ConvertTo-RowLine $byId[$rowId]))) { $wrong += "$rowId would hold an e-mail address, an account's path, a token or a key." } }
    if ($wrong.Count -gt 0) { Stop-Refused $wrong }
    Set-RowLines $RowIds
    Save-Register
}

function Stop-Refused([string[]]$Said) {
    $Said | ForEach-Object { Write-Host "decisions: $_" }
    Write-Host 'decisions: refused, nothing was written.'
    exit 1
}

# The git folders of a folder, its own and the repository's: two that differ are a linked worktree. $null outside git.
function Get-GitFolders([string]$Folder) {
    $asked = Invoke-Git @('rev-parse', '--path-format=absolute', '--git-dir', '--git-common-dir') $Folder
    if ($asked.Code -ne 0) { return $null }
    $both = @($asked.Text.Split([char]10) | ForEach-Object { $_.Trim().TrimEnd('/') } | Where-Object { $_ })
    return [pscustomobject]@{ Common = $both[1]; Linked = ($both[0] -ine $both[1]) }
}

# A decision is written in the main checkout alone. A register outside any repository (a test's) is anybody's; one of
# this repository is refused to the script of a linked worktree, wherever the file is.
function Stop-InWorktree {
    # Before the first copy the register's folder may not be there; the one above it is.
    $ofFile = Get-GitFolders $(if (Test-Path -LiteralPath $registerFolder) { $registerFolder } else { $placeRoot })
    if ($null -eq $ofFile -and $File) { return }
    $ofScript = Get-GitFolders $PSScriptRoot
    if ($null -eq $ofFile -or $ofFile.Linked -or ($null -ne $ofScript -and $ofScript.Linked -and $ofScript.Common -ieq $ofFile.Common)) {
        Stop-Refused 'the register is written by the coordinator in the main checkout alone. Write it in your report under Decisions.'
    }
}

# The ids of one text with commas, or of a list.
function Get-Ids($Given) { return @($Given | ForEach-Object { "$_" -split ',' } | Where-Object { $_.Trim() } | ForEach-Object { Get-IdGiven $_ } | Select-Object -Unique) }

# The tags of one text with commas, or of a list.
function Get-TagsGiven($Given) { return @($Given | ForEach-Object { "$_" -split ',' } | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ } | Select-Object -Unique) }

if (($Add -or $Held -or $Retag -or $Link -or $LinksFile -or $Unlink -or $Confirm -or $Begin) -and @($Words | Where-Object { $_ }).Count -gt 0) { Stop-Usage "these words belong to no option: $($Words -join ' '). Put each text in quotes." }
if (($Replaces -or $Beside -or $BesideWhy -or $EntryFile) -and -not $Add) { Stop-Usage '-Replaces, -Beside, -BesideWhy and -EntryFile go with -Add.' }
if ($To -and (-not $Link -or $Add)) { Stop-Usage '-To goes with -Link D-n; with -Add give the places to -Link.' }
if ($Begin) {
    Stop-InWorktree
    $wrong = @(Get-FileFaults)
    if ($wrong.Count -gt 0) { Stop-Refused $wrong }
    [void](New-Item -ItemType Directory -Force -Path $registerFolder)
    # A copy that overwrites nothing, should the register have come in the meantime.
    [IO.File]::Copy($readPath, $registerPath, $false)
    Write-Host "decisions: $registerName is in place. $countLine"
    exit 0
}
if ($Add -or $Held -or $Retag -or $Link -or $LinksFile -or $Unlink -or $Confirm) {
    Stop-InWorktree
    $standsBroken = @(Get-FileFaults)
    # A link whose place went is what -Link and -Unlink mend, so it stops neither.
    if ($LinksFile -or $Unlink -or -not ($Add -or $Held -or $Retag -or $Confirm)) { $standsBroken = @($standsBroken | Where-Object { -not $_.Contains($deadLink) }) }
    if ($standsBroken.Count -gt 0) { Stop-Refused (@($standsBroken) + "mend $registerName first.") }
}

if ($Held) {
    $wanted = Get-IdGiven $Held
    if (-not $Where.Trim()) { Stop-Usage 'say the place: -Held D-n -Where <place>.' }
    if (-not $byId.ContainsKey($wanted)) { Stop-Refused "no row has the id $wanted." }
    $row = $byId[$wanted]
    if ($row.state -ceq 'replaced') { Stop-Refused "$wanted was replaced; $((Get-Standing $row).id) stands." }
    $row.held = 'yes'
    $row.where = $Where.Trim()
    Save-Changed $wanted
    Write-Host "decisions: $wanted is held: $($row.where)"
    exit 0
}

if ($Confirm) {
    $wanted = @(Get-Ids $Confirm)
    $day = if ($Date.Trim()) { $Date.Trim() } else { [DateTime]::Now.ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture) }
    $problems = @(foreach ($rowId in $wanted) {
        if (-not $byId.ContainsKey($rowId)) { "no row has the id $rowId." }
        elseif ($byId[$rowId].state -ceq 'replaced') { "$rowId was replaced; $((Get-Standing $byId[$rowId]).id) stands." }
        elseif ($byId[$rowId].state -ceq 'approved') { "$rowId is approved already." }
    })
    if ($problems.Count -gt 0) { Stop-Refused $problems }
    foreach ($rowId in $wanted) { $byId[$rowId].state = 'approved'; $byId[$rowId].basis = 'said'; $byId[$rowId].date = $day }
    Save-Changed $wanted
    Write-Host "decisions: confirmed on ${day}: $($wanted -join ', ')."
    exit 0
}

if ($Retag) {
    $wanted = Get-IdGiven $Retag
    $wantedTags = @(Get-TagsGiven $Tag)
    if ($wantedTags.Count -eq 0) { Stop-Usage 'say the tags: -Retag D-n -Tag <tag>,<tag>.' }
    if (-not $byId.ContainsKey($wanted)) { Stop-Refused "no row has the id $wanted." }
    $byId[$wanted].tags = [object[]]$wantedTags
    Save-Changed $wanted
    Write-Host "decisions: $wanted has the tags $($wantedTags -join ', ')."
    exit 0
}

if ($Unlink) {
    $wanted = Get-IdGiven $Unlink
    if (-not $Answer.Trim()) { Stop-Usage 'say the answer: -Unlink D-n -Answer <text>.' }
    if (-not $byId.ContainsKey($wanted)) { Stop-Refused "no row has the id $wanted." }
    $row = $byId[$wanted]
    if (@(Get-Links $row).Count -eq 0) { Stop-Refused "$wanted has no link." }
    foreach ($one in (Get-Links $row)) { if ($null -ne (Get-Place $one)) { Stop-Refused "$one is there and holds the answer of ${wanted}: change it there." } }
    $row.link = @()
    $row.answer = $Answer.Trim()
}
elseif ($LinksFile -or ($Link -and -not $Add)) {
    $asked = @([pscustomobject]@{ id = "$Link"; link = @(Get-PlacesGiven $To) })
    if ($LinksFile) {
        if ($Link) { Stop-Usage 'give the links by -LinksFile or by -Link, not by both.' }
        if (-not (Test-Path -LiteralPath $LinksFile -PathType Leaf)) { Stop-Usage "there is no file $LinksFile." }
        try { $asked = @([IO.File]::ReadAllLines((Resolve-Path -LiteralPath $LinksFile).ProviderPath, [Text.Encoding]::UTF8) | Where-Object { $_.Trim() } | ForEach-Object { $_ | ConvertFrom-Json }) }
        catch { Stop-Refused "$LinksFile has a line that does not parse as JSON." }
    }
    $problems = @()
    $wanted = @()
    foreach ($one in $asked) {
        $rowId = Get-IdGiven "$($one.id)"
        $places = @(Get-Links $one)
        if (-not $byId.ContainsKey($rowId)) { $problems += "no row has the id $rowId."; continue }
        if ($places.Count -eq 0) { $problems += "$rowId gets no place: say it, -Link $rowId -To <place>."; continue }
        if ($byId[$rowId].state -ceq 'replaced') { $problems += "$rowId was replaced, and no place in force holds its answer; $((Get-Standing $byId[$rowId]).id) stands."; continue }
        $byId[$rowId].link = $places
        $byId[$rowId].answer = ''
        $wanted += $rowId
    }
    if ($problems.Count -gt 0) { Stop-Refused $problems }
}
if ($Unlink -or $LinksFile -or ($Link -and -not $Add)) {
    Save-Changed $wanted
    foreach ($rowId in $wanted) { Write-Host "decisions: ${rowId}: $(Get-Said $byId[$rowId])" }
    exit 0
}

if ($Add) {
    $fields ='topic', 'area', 'question', 'answer', 'link', 'why', 'whose', 'basis', 'date', 'home', 'weight', 'where', 'related', 'tags', 'replaces', 'beside'
    $given = @()
    if ($EntryFile) {
        if ("$Topic$Area$Question$Answer$Link$Why$Whose$Basis$Date$HomeKind$Weight$Where$Tag$Replaces$Beside$BesideWhy") { Stop-Usage 'give the decision by -EntryFile or by the options, not by both.' }
        if (-not (Test-Path -LiteralPath $EntryFile -PathType Leaf)) { Stop-Usage "there is no file $EntryFile." }
        try { $given = @(([IO.File]::ReadAllText((Resolve-Path -LiteralPath $EntryFile).ProviderPath, [Text.Encoding]::UTF8) | ConvertFrom-Json) | ForEach-Object { $_ }) }
        catch { Stop-Refused "$EntryFile does not parse as JSON." }
        if ($given.Count -eq 0) { Stop-Refused "$EntryFile holds no decision." }
    } else {
        if ((@(Get-Ids $Beside).Count -gt 0) -ne [bool]$BesideWhy.Trim()) { Stop-Usage '-Beside D-n and -BesideWhy <why both hold> go together.' }
        $given = @([pscustomobject]@{ topic = $Topic; area = $Area; question = $Question; answer = $Answer; link = $Link; why = $Why; whose = $Whose; basis = $Basis; date = $Date; home = $HomeKind; weight = $Weight; where = $Where; tags = $Tag; replaces = $Replaces
            beside = @(Get-Ids $Beside | ForEach-Object { [pscustomobject]@{ id = $_; why = $BesideWhy.Trim() } }) })
    }

    Read-RowWords
    $problems = @()
    $unanswered = @()
    $fresh = @()
    $changedIds = @()
    $next = [int]$register.next
    $allRows = New-Object System.Collections.Generic.List[object]
    foreach ($row in $rows) { $allRows.Add($row) }
    foreach ($entry in $given) {
        $newId = "D-$next"
        $next++
        foreach ($member in @($entry.PSObject.Properties.Name)) { if ($fields -cnotcontains $member) { $problems += "a decision has no '$member': its members are $($fields -join ', ')." } }
        $needed = @('topic', 'area', 'question', 'why', 'whose', 'basis', 'home', 'tags')
        $places = @(Get-PlacesGiven $entry.link)
        if ($places.Count -eq 0) { $needed += 'answer' }
        $ofMaintainer = "$($entry.whose)".Trim() -ceq 'maintainer'
        if ($ofMaintainer) { $needed += 'date' }
        $lacks = @($needed | Where-Object { -not "$($entry.$_)".Trim() })
        if ($lacks.Count -gt 0) { $problems += "the decision '$($entry.topic)' says no $($lacks -join ', ')."; continue }

        $olderIds = @(Get-Ids $entry.replaces)
        $stands = @($entry.beside | Where-Object { $_ } | ForEach-Object { [pscustomobject]@{ id = (Get-IdGiven "$($_.id)"); why = "$($_.why)".Trim() } })
        $made = [pscustomobject][ordered]@{
            id = $newId; topic = "$($entry.topic)".Trim(); area = "$($entry.area)".Trim(); question = "$($entry.question)".Trim()
            answer = "$($entry.answer)".Trim(); link = $places; why = "$($entry.why)".Trim(); state = $(if ($ofMaintainer) { 'approved' } else { 'candidate' })
            whose = "$($entry.whose)".Trim(); basis = "$($entry.basis)".Trim(); date = "$($entry.date)".Trim(); home = "$($entry.home)".Trim()
            held = $(if ("$($entry.where)".Trim()) { 'yes' } else { 'no' }); where = "$($entry.where)".Trim(); weight = "$($entry.weight)".Trim()
            related = @(@(Get-Ids $entry.related) + $olderIds + @($stands | ForEach-Object { $_.id }) | Select-Object -Unique); replacedBy = ''; tags = @(Get-TagsGiven $entry.tags); beside = $stands
        }
        if (-not $made.date) { $made.date = [DateTime]::Now.ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture) }
        if (-not $made.weight) { $made.weight = 'normal' }

        $same = @($rows | Where-Object { $_.question -ieq $made.question -and $_.answer -ieq $made.answer -and "$($_.link)" -ieq "$places" })
        if ($same.Count -gt 0) { $problems += "$((Get-Standing $same[0]).id) stands for the same question with $($same[0].id)'s very answer: nothing is added."; continue }

        # The near rows, each to be answered for; a replaced one by what stands for it.
        $near = @(Get-Like $made)
        $answered = @(@($olderIds) + @($stands | ForEach-Object { $_.id }) | Where-Object { $byId.ContainsKey($_) } | ForEach-Object { $_; (Get-Standing $byId[$_]).id })
        foreach ($row in $near) { if ($answered -cnotcontains $row.id) { $unanswered += [pscustomobject]@{ Topic = $made.topic; Row = $row } } }

        foreach ($olderId in $olderIds) {
            if (-not $byId.ContainsKey($olderId)) { $problems += "no row has the id $olderId, so $($made.topic) cannot replace it." }
            elseif ($byId[$olderId].state -ceq 'replaced') { $problems += "$olderId was replaced already; $((Get-Standing $byId[$olderId]).id) stands: replace that one." }
            elseif ($made.state -ceq 'candidate' -and $byId[$olderId].state -ceq 'approved') { $problems += "$olderId is approved, and a candidate replaces no approved row: ask the maintainer." }
            else {
                $byId[$olderId].state = 'replaced'
                $byId[$olderId].replacedBy = $newId
                $changedIds += $olderId
            }
        }
        $byId[$newId] = $made
        $allRows.Add($made)
        $fresh += $made
        if ($private.IsMatch((ConvertTo-RowLine $made))) { $problems += "the decision '$($made.topic)' holds an e-mail address, an account's path, a token or a key." }
    }
    $problems += @(Get-Faults $allRows $byId $next)
    if ($problems.Count -gt 0) { Stop-Refused $problems }
    if ($unanswered.Count -gt 0) {
        $topicSaid = ''
        foreach ($one in $unanswered) {
            if ($one.Topic -cne $topicSaid) { $topicSaid = $one.Topic; Write-Output "Near $($topicSaid):" }
            Write-Row $one.Row
        }
        Write-Host 'decisions: nothing was written. Say for each row above what it is: -Replaces D-n when the new decision wins, or -Beside D-n -BesideWhy <words> when both hold. Where one says the same already, add nothing.'
        exit 2
    }

    Set-RowLines $changedIds
    $last = -1
    for ($index = 0; $index -lt $lines.Count; $index++) {
        if ($rowStart.IsMatch($lines[$index])) { $last = $index }
        elseif ($last -lt 0 -and $lines[$index] -match '^(\s*"next"\s*:\s*)[0-9]+(.*)$') { $lines[$index] = $Matches[1] + $next + $Matches[2] }
    }
    if ($last -lt 0) { Stop-Refused "$registerName has no row to write after." }
    if (-not $lines[$last].TrimEnd().EndsWith(',')) { $lines[$last] = $lines[$last].TrimEnd() + ',' }
    $newLines = @(for ($index = 0; $index -lt $fresh.Count; $index++) { (ConvertTo-RowLine $fresh[$index]) + $(if ($index -lt $fresh.Count - 1) { ',' } else { '' }) })
    $lines.InsertRange($last + 1, [string[]]$newLines)
    Save-Register
    foreach ($made in $fresh) {
        $before = @($changedIds | Where-Object { $byId[$_].replacedBy -ceq $made.id })
        Write-Host "decisions: added $($made.id), $($made.state)$(if ($before.Count -gt 0) { ", replaces $($before -join ', ')" }): $(Get-Said $made)"
    }
    exit 0
}

# ---- the questions ----
if ($Tags) {
    $standing = @($rows | Where-Object { $_.state -cne 'replaced' })
    Write-Output "The tags, each with how many of the $($standing.Count) rows that stand have it."
    $many = @{}
    foreach ($row in $standing) { foreach ($one in $row.tags) { $many["$one"] = 1 + $many["$one"] } }
    foreach ($one in $tagWords.Keys) { Write-Output "$one, $([int]$many[$one]): $($tagWords[$one])" }
    exit 0
}

if ($Count) {
    Write-Output $countLine
    Write-Output 'By home:'
    foreach ($group in @(Sort-Ordinal @($rows | Group-Object -Property home) { $_.Name })) {
        $ofState = foreach ($value in $known['state']) {
            $many = @($group.Group | Where-Object { $_.state -ceq $value }).Count
            if ($many -gt 0) { "$value $many" }
        }
        Write-Output "$($group.Name): $($ofState -join ', ')."
    }
    exit 0
}

if ($Weight -and -not $Unheld) { Stop-Usage '-Weight goes with -Unheld or -Add.' }
if ($Unheld) {
    if ($Weight -and $known['weight'] -cnotcontains $Weight) { Stop-Usage "a weight is $($known['weight'] -join ', ')." }
    $approved = @($rows | Where-Object { $_.state -ceq 'approved' -and (-not $Weight -or $_.weight -ceq $Weight) })
    $loose = @($approved | Where-Object { $_.held -ceq 'no' })
    Write-Output "$($loose.Count) approved decisions that no place holds."
    foreach ($group in @(Sort-Ordinal @($loose | Group-Object -Property home) { $_.Name })) {
        Write-Output "$($group.Name), $($group.Count):"
        foreach ($row in @(Get-Newest $group.Group)) { Write-Output "$($row.id), $($row.weight). $(Get-Said $row)" }
    }
    exit 0
}

if ($Id) {
    $wanted = Get-IdGiven $Id
    if (-not $byId.ContainsKey($wanted)) { Write-Host "decisions: no row has the id $wanted."; exit 1 }
    $row = $byId[$wanted]
    Write-Output "$($row.id), $($row.state), weight $($row.weight): $($row.topic)"
    Write-Output "Area: $($row.area)"
    Write-Output "Tags: $(@($row.tags) -join ', ')"
    Write-Output "Question: $($row.question)"
    if (@(Get-Links $row).Count -eq 0) { Write-Output "Answer: $($row.answer)" } else { Get-PlaceLines $row }
    Write-Output (Get-Who $row)
    if ("$($row.why)") { Write-Output "Why: $($row.why)" }
    Write-Output (Get-HeldLine $row $true)
    if ($row.state -ceq 'replaced') {
        $end = Get-Standing $row
        Write-Output "Replaced. What stands is $($end.id): $(Get-Said $end)"
    }
    $stands = @{}
    foreach ($other in @($row.beside | Where-Object { $_ })) { $stands[$other.id] = $other.why }
    foreach ($other in @($row.related | Where-Object { $_ })) {
        $topicOf = if ($byId.ContainsKey($other)) { $byId[$other].topic } else { 'no such row' }
        if ($stands.ContainsKey($other)) { Write-Output "Stands beside: $other, $topicOf. Both hold: $($stands[$other])" }
        else { Write-Output "Related: $other, $topicOf" }
    }
    exit 0
}

$each = @(Get-Each $Words)
if ($Old) {
    if ($each.Count -eq 0) { Stop-Usage 'say the words: -Old <words>.' }
    $pattern = @()
    foreach ($word in $each) { if ($pattern.Count -gt 0) { $pattern += '--and' }; $pattern += '-e'; $pattern += $word }
    # axChatCloud's files in any folder of them, left out of the first commit and alone in the second.
    $sources = @(
        @{ Commit = $OldCommit; Paths = @(':(top)src', ':(top)docs', ':(top,glob)*.md', ':(top,exclude,icase,glob)**/axchatcloud*/**') }
        @{ Commit = $OldChatCommit; Paths = @(':(top,icase,glob)src/axchatcloud*/**', ':(top,icase,glob)docs/axchatcloud*/**') }
    )
    $found = @(foreach ($source in $sources) {
        if ((Invoke-Git @('cat-file', '-e', "$($source.Commit)^{commit}")).Code -ne 0) { Write-Host "decisions: git has no commit $($source.Commit) here, so the old text cannot be read."; exit 1 }
        $hits = Invoke-Git (@('grep', '-I', '-n', '-i', '-F', '--no-color', '--full-name') + $pattern + @($source.Commit, '--') + $source.Paths)
        if ($hits.Code -gt 1) { Write-Host "decisions: git grep failed at $($source.Commit)."; exit 1 }
        @($hits.Text.Split([char]10) | ForEach-Object {
            $cut = [regex]::Match($_, '^[^:]+:([^:]+):([0-9]+):(.*)$')
            if ($cut.Success) { "$($cut.Groups[1].Value), line $($cut.Groups[2].Value): $(Get-Cut $cut.Groups[3].Value.Trim())" }
        })
    })
    Write-Output 'Old text, not a decision:'
    if ($found.Count -eq 0) { Write-Output 'Nothing holds these words.' }
    $found | Select-Object -First $mostOldHits
    if ($found.Count -gt $mostOldHits) { Write-Output "$($found.Count - $mostOldHits) more lines hold them: give more words." }
    exit 0
}

if ($State -and $known['state'] -cnotcontains $State) { Stop-Usage "a state is $($known['state'] -join ', ')." }
$askedTags = @(Get-TagsGiven $Tag)
foreach ($one in $askedTags) { if (-not $tagWords.ContainsKey($one)) { Stop-Usage "there is no tag ${one}: -Tags prints the list." } }
if ($each.Count -eq 0 -and $askedTags.Count -eq 0 -and -not $Area -and -not $State) { Stop-Usage 'say the words to search for, or -Tag, -Tags, -Area, -State, -Id, -Unheld, -Count, -Old, -Add, -Held, -Retag, -Link, -LinksFile, -Unlink, -Confirm, -Begin or -Check; the header says each.' }

# A row as it is shown: the one that stands for it, unless the replaced ones themselves are asked for.
function Get-Shown($Row) { if ($State -ceq 'replaced') { return $Row } else { return Get-Standing $Row } }
function Test-Wanted($Row) {
    if ($State -and $Row.state -cne $State) { return $false }
    foreach ($one in $askedTags) { if ($Row.tags -cnotcontains $one) { return $false } }
    return (-not $Area) -or (Test-HoldsAll "$($Row.area)" (Get-Each $Area))
}

# The words asked for: those compared by stem, and those with a sign in them, looked for as they are written.
$asWritten = @($each | Where-Object { $_ -match '[^A-Za-z0-9.,;:?!''"()]' })
$compared = @((Get-WordCounts (@($each | Where-Object { $asWritten -cnotcontains $_ }) -join ' ') '' '').Keys)
if ($each.Count -gt 0 -and $compared.Count -eq 0 -and $asWritten.Count -eq 0) { Stop-Usage 'these words are in every row: give one that says what it is about.' }
if ($compared.Count -gt 0) {
    # From here on only the words of the rows that may be one of those asked for are worked out.
    $startsAsked = @{}
    foreach ($word in $compared) { foreach ($start in @($word.Substring(0, 2)) + @($groupStarts[$word])) { if ($start) { $startsAsked[$start] = $true } } }
    Read-RowWords
}

$shown = @{}
$hits = @(foreach ($row in $rows) {
    if ($asWritten.Count -gt 0 -and -not (Test-HoldsAll "$($row.topic) $($row.area) $($row.question) $(Get-AnswerText $row) $($row.why)" $asWritten)) { continue }
    $theirs = $rowWords[$row.id]
    $lacking = $false
    foreach ($word in $compared) { if ($null -eq $theirs[$word]) { $lacking = $true; break } }
    if ($lacking) { continue }
    $end = Get-Shown $row
    if ($shown.ContainsKey($end.id) -or -not (Test-Wanted $end)) { continue }
    $shown[$end.id] = $true
    $end
})

# The near rows: the words each holds by their weight, as a part of the weight of all the words asked for.
$near = @()
if ($compared.Count -gt 1) {
    $weights = @{}
    $allWeight = 0.0
    foreach ($word in $compared) { $weights[$word] = Get-WordWeight $word; $allWeight += $weights[$word] }
    $scored = @(foreach ($row in $rows) {
        $theirs = $rowWords[$row.id]
        $has = 0.0
        $score = 0.0
        foreach ($word in $compared) { if ($theirs[$word]) { $has += $weights[$word]; $score += $theirs[$word] * $weights[$word] } }
        if ($has -gt 0 -and $has -ge $nearPart * $allWeight) { [pscustomobject]@{ Row = $row; Score = $score } }
    })
    $near = @(foreach ($one in @(Get-Best $scored)) {
        $end = Get-Shown $one.Row
        if ($shown.ContainsKey($end.id) -or -not (Test-Wanted $end)) { continue }
        $shown[$end.id] = $true
        $end
    }) | Select-Object -First $mostNear
}

if ($hits.Count -eq 0) { Write-Output $(if (@($near).Count -gt 0) { 'No row holds all these words.' } else { 'No decision on this.' }) }
$decided = @($hits | Where-Object { $_.state -cne 'candidate' })
$open = @($hits | Where-Object { $_.state -ceq 'candidate' })
foreach ($row in @(Get-Newest $decided)) { Write-Row $row }
if ($open.Count -gt 0) {
    Write-Output 'Not decided, ask or choose:'
    foreach ($row in @(Get-Newest $open)) { Write-Row $row }
}
if (@($near).Count -gt 0) {
    Write-Output 'Near:'
    foreach ($row in @($near)) { Write-Output "$($row.id)$(if ($row.state -ceq 'candidate') { ', not decided' }). $($row.question) $(Get-Said $row)" }
}
exit 0
