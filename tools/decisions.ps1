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
leads to the one that stands. A row with a link prints the place's own words, read from the file at that moment. Before
them stand at most two signposts that fit the words, "Look in: KeyTable. ...", and a line for each word of the search that
is no longer used, from the table of words (src\AxKit.Core\Contracts\WordTable.cs): "Helper is now utility: ...". Such a
word finds the rows with the present one too, and a present one those with the word it took the place of. Where no
approved row holds every word, the last lines say so and name what to search next, spec\when-no-answer.md.

  -Area <words>, -State <approved|candidate|replaced>, -Tag <tag>[,<tag>]    narrow it, with words or alone
  -Tags                     the closed list of tags, each with the count of its rows
  -Id D-n                   one row whole, with its related rows
  -Unheld [-Weight high]    the approved rows no place holds yet, by home
  -Count                    the counts by state and by home
  -Signposts                every signpost: a question, and the table or page that answers it
  -LooseRows                the rows of the contract tables that no approved decision names, by table
  -LoosePlaces                   the rows called held that say no place a check can find, each with what is missing and the
                            links its words would make
  -Old <words>              the old code and documents in git, 30 lines at most: text, not a decision. They are read at
                            the tag before-clean-point, and while git has no such tag at the two commits below

Adding and changing, by the coordinator in the main checkout alone: in a linked worktree these refuse, and a builder
writes the decision into its report. An id is given from "next" and never used again, no row is deleted, and what the
check refuses is not written:

  -Add -Topic <short-name> -Area <part> -Tag <tag>[,<tag>] -Question <text> -Answer <text, 200 characters at most>
       -Why <text> -Whose <maintainer|assistant|program> -Basis <said|approved-whole|told|implied>
       -Date <yyyy-mm-dd> -Home <kind of place> [-Weight <high|normal|low>] [-Where <the place that holds it>]
       [-Replaces D-n [-AskedOn <yyyy-mm-dd>]] [-Beside D-n -BesideWhy <words>]; -Link <place>[,<place>] in place of
       -Answer. An approved row is replaced only once the maintainer said yes to a question that showed the old words
       and the new ones: -AskedOn is the day of that yes, not before the old row's and not after today, and stays with
       the new row; without it both are printed, and nothing is written. The day is typed, and no record proves it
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
  -SignpostsFile <file.json>      the whole list of signposts put in place, all or nothing: a list of { "question",
                                  "also" (other ways of asking it), "tags", "to" }

A place is KeyTable:Undo (a table of the contracts and the id of a row), rules.json:one-window (a JSON table and an id)
or pieces.md#The dialog (a page and its heading), the last two under docs\axKit. A home is rule, security-rule, risk,
procedure, plan, measurement, all-apps, none, or app:, contract: or piece: with a name. A signpost alone leads to a whole
table (KeyTable) or file (pieces.md, spec/decisions.json), a script's with its option. What the maintainer decided is
approved and needs its date; the rest is a candidate, and a candidate replaces no approved row.

-Add prints the rows most like the new one (three at most, each at least a quarter alike), writes nothing and ends with
2, until the call says for each what it is: -Replaces, the new one wins; or -Beside, both hold, and why.

-Check, one of the quick checks (tools\pages.ps1), prints a line for each fault of the members, values, tags, ids and
links, with the row and what to do, and for anything private (never printed). And no row changes in silence: against the
committed file, at HEAD and at the commit HEAD shares with origin/main, no row is gone, no id used again, and of a row
only state, replacedBy, held, where, home, weight, related, beside, tags and link differ, the answer only where a link
came or its place went, and basis and date only where a candidate was confirmed; a new row that took the place of an
approved one has the day of the maintainer's yes (asked); and a row of a contract table that a decision leads to changes
only with that decision: a new one is linked with the row, or the old one is replaced or linked anew. Where there is no
earlier commit to compare with, as on GitHub, a line says so. A row called held, whole or in part, or not checked, has a
link, is named by a rule, a word or a row, or says under "where" a file that is there with a heading or an id of it, and no
line number, which moves. What stands under "where" is held to that beside a link too. The rows that are not so wait by
name, under the law decision-held in tools\Core\waiting.json or the kind place in tools\Core\gaps.json. A word of WordTable
has a place and tags
that are there, and it and its decision name each other; no pair of it stands in decision-words.json too. Once the
signposts are there they stay, each leads to what exists, and every contract table and every file of spec has one. Exit
code 1 on a fault, 2 when the call is wrong or near rows are not answered for.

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
    [switch]$Signposts,
    [switch]$LooseRows,
    [switch]$LoosePlaces,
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
    [string]$AskedOn = '',
    [string]$EntryFile = '',
    [string]$Retag = '',
    [string[]]$Link = @(),
    [string[]]$To = @(),
    [string]$LinksFile = '',
    [string]$Unlink = '',
    [string[]]$Confirm = @(),
    [string]$Begin = '',
    [string]$SignpostsFile = '',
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
    @{ Form = '^(?!spec/)([A-Za-z0-9][A-Za-z0-9/-]*\.json):(\S.*)$'; Folder = 'docs/axKit'; Ending = ''; Kind = 'json' }
    @{ Form = '^(?!spec/)([A-Za-z0-9][A-Za-z0-9/-]*\.md)#(\S.*)$'; Folder = 'docs/axKit'; Ending = ''; Kind = 'page' }
    @{ Form = '^spec/([A-Za-z0-9][A-Za-z0-9/-]*\.json):(\S.*)$'; Folder = 'spec'; Ending = ''; Kind = 'json' }
    @{ Form = '^spec/([A-Za-z0-9][A-Za-z0-9/-]*\.md)#(\S.*)$'; Folder = 'spec'; Ending = ''; Kind = 'page' }
)

$members = 'id', 'topic', 'area', 'tags', 'question', 'answer', 'link', 'why', 'state', 'whose', 'basis', 'date', 'home', 'held', 'where', 'weight', 'related', 'replacedBy'
$lists = 'related', 'tags', 'link'
# Only a row that was added beside another has the first, and only one that took the place of an approved row the second,
# the day of the maintainer's yes; both after the rest.
$besideMember = 'beside'
$askedMember = 'asked'
# Where a search that found nothing goes on, and the tag of the last commit with the old program whole.
$whenNoAnswer = 'spec/when-no-answer.md'
$oldTag = 'before-clean-point'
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
# The signposts of a search: at most so many, each with a way of asking at least this much alike, by the words' weight.
$mostSignposts = 2
$leastFit = 0.5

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
# The rows of a contract table by id. A row begins with new( and its id, and ends where the next begins or the list closes;
# notes are left out.
function Read-TableRows([string]$Source) {
    $of = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
    foreach ($found in [regex]::Matches($Source, '(?ms)^[ \t]+(new\((?:\w+\.)?(\w+)[,)].*?)(?=^[ \t]+new\(|^[ \t]*\]|\z)')) {
        $row = [regex]::Replace([regex]::Replace($found.Groups[1].Value, '(?m)^\s*//.*$', ''), '\s+', ' ').Trim().TrimEnd(',')
        $rowId = $found.Groups[2].Value
        if ($of.ContainsKey($rowId)) { $of[$rowId] += "; $row" } else { $of[$rowId] = $row }
    }
    return , $of
}
function Read-PlaceFile($PlaceKind, [string]$Name) {
    $at = "$($PlaceKind.Folder)/$Name$($PlaceKind.Ending)"
    if ($placeFiles.ContainsKey($at)) { return $placeFiles[$at] }
    $path = Join-Path $placeRoot $at
    $of = $null
    if (Test-Path -LiteralPath $path -PathType Leaf) {
        $of = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
        $source = [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8)
        if ($PlaceKind.Kind -ceq 'table') {
            $of = Read-TableRows $source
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

# ---- the table of words ----
# The rows of WordTable, read as text: the word, its meaning, the words not used for it (without a sense, for nothing at
# all), its tags, its place and its decision. None where the table is not there.
$wordRows = New-Object System.Collections.Generic.List[object]
$wordsUnread = New-Object System.Collections.Generic.List[string]
function Read-WordTable {
    $of = Read-PlaceFile $placeKinds[0] 'WordTable'
    if ($null -eq $of) { return }
    foreach ($wordId in $of.get_Keys()) {
        $found = [regex]::Match($of[$wordId], '^new\(WordId\.\w+, "([^"]+)", "([^"]+)", \[(.*?)\], \[([^\]]*)\], "([^"]*)"(?:, "([^"]*)")?\)$')
        if (-not $found.Success) { $wordsUnread.Add($wordId); continue }
        $not = @(foreach ($one in [regex]::Matches($found.Groups[3].Value, '(?:Never|InOneSense)\("([^"]+)"(?:, "([^"]+)")?\)')) { [pscustomobject]@{ Said = $one.Groups[1].Value; Sense = $one.Groups[2].Value } })
        $wordRows.Add([pscustomobject]@{ Id = $wordId; Word = $found.Groups[1].Value; Means = $found.Groups[2].Value; Not = $not
            Tags = @([regex]::Matches($found.Groups[4].Value, '"([^"]+)"') | ForEach-Object { $_.Groups[1].Value }); Place = $found.Groups[5].Value; Decision = $found.Groups[6].Value })
    }
}

# Where a word or phrase begins among these words, or -1. One with a capital is a name and is met only as it is written.
function Find-Phrase([string[]]$In, [string]$Phrase) {
    $parts = $Phrase.Split(' ')
    for ($at = 0; $at -le $In.Count - $parts.Count; $at++) {
        $same = 0
        foreach ($part in $parts) {
            $there = $In[$at + $same]
            if ($Phrase -cmatch '[A-Z]') { if ($there -cne $part) { break } }
            elseif ((Get-Stem $there.ToLowerInvariant()) -cne (Get-Stem $part)) { break }
            $same++
        }
        if ($same -eq $parts.Count) { return $at }
    }
    return -1
}

# The words of a search that the table has something to say of: Lines, a line for each old one and what it is now; Alike,
# by the word, every way the register may say the thing; and Rest, the words of the search that are in none of these.
function Get-WordLeads([string[]]$Asked) {
    $met = @(foreach ($row in $wordRows) {
        foreach ($old in $row.Not) { $at = Find-Phrase $Asked $old.Said; if ($at -ge 0) { [pscustomobject]@{ Row = $row; Said = $old.Said; Sense = $old.Sense; At = $at; End = $at + $old.Said.Split(' ').Count } } }
        $at = Find-Phrase $Asked $row.Word
        if ($at -ge 0) { [pscustomobject]@{ Row = $row; Said = $row.Word; Sense = $null; At = $at; End = $at + $row.Word.Split(' ').Count } }
    })
    # A word inside a longer one that is met says nothing by itself: the palette of a command palette.
    $met = @(foreach ($one in $met) { if (@($met | Where-Object { $_.At -le $one.At -and $_.End -ge $one.End -and ($_.End - $_.At) -gt ($one.End - $one.At) }).Count -eq 0) { $one } })
    $alike = @{}
    $gone = @{}
    $said = @(foreach ($one in $met) {
        $isWord = @($wordRows | Where-Object { $_.Word -ceq $one.Said }).Count -gt 0
        if ($one.Said -cne $one.Row.Word) { "$($one.Said.Substring(0, 1).ToUpperInvariant())$($one.Said.Substring(1))$(if ($isWord) { ", for $($one.Sense)," }) is now $($one.Row.Word): $($one.Row.Means)." }
        # A word that is right in another sense finds itself alone: which sense was meant nobody here can tell.
        $ways = @(if ($one.Said -ceq $one.Row.Word) { $one.Row.Not | Where-Object { -not $_.Sense } | ForEach-Object { $_.Said } } elseif (-not $isWord) { $one.Row.Word })
        if ($ways.Count -eq 0) { continue }
        $alike[$one.Said] = @(@($alike[$one.Said]) + $one.Said + $ways | Where-Object { $_ } | Select-Object -Unique)
        for ($at = $one.At; $at -lt $one.End; $at++) { $gone[$at] = $true }
    })
    return [pscustomobject]@{ Lines = $said; Alike = $alike; Rest = @(for ($at = 0; $at -lt $Asked.Count; $at++) { if (-not $gone[$at]) { $Asked[$at] } }) }
}

# What is wrong in the table of words: a place or a tag that is not there, a decision that does not lead back, or a pair
# that the words of the search have as well.
function Get-WordFaults {
    foreach ($wordId in $wordsUnread) { "WordTable:$wordId does not read: write its row in the form of the others, the word, its meaning, two lists, the place and the decision." }
    $decisionOf = @{}
    foreach ($row in $wordRows) {
        $name = "WordTable:$($row.Id)"
        $decisionOf[$name] = $row.Decision
        if ($null -eq (Get-Place $row.Place)) { "$name has the place '$($row.Place)', $($deadLink): name the place that defines it now." }
        if ($row.Tags.Count -eq 0) { "$name has no tag: give it at least one of the list at the top of the register." }
        foreach ($one in $row.Tags) { if (-not $tagWords.ContainsKey($one)) { "$name has the tag '$one', which the list at the top of the register does not have: -Tags prints the list." } }
        if ($row.Decision) {
            $decided = if ($byId.ContainsKey($row.Decision)) { $byId[$row.Decision] } else { $null }
            if ($null -eq $decided) { "$name names $($row.Decision), and no row has that id: correct it." }
            elseif ($decided.state -ceq 'replaced') { "$name names $($row.Decision), which was replaced: name $((Get-Standing $decided).id)." }
            elseif (@(Get-Links $decided) -cnotcontains $name) { "$name names $($row.Decision), whose link does not lead back: link it (-Link $($row.Decision) -To $name), or name the right one." }
        }
        foreach ($old in $row.Not) {
            # A name on the screen is not the plain word: Edit and Change beside edit and change.
            if ($old.Said -cmatch '[A-Z]') { continue }
            $group = $groupOf[(Get-Stem $old.Said.ToLowerInvariant())]
            if ($group -and $group -ceq $groupOf[(Get-Stem $row.Word.ToLowerInvariant())]) { "tools/decision-words.json has '$($old.Said)' and '$($row.Word)' in one group, and $name has the pair: take '$($old.Said)' out of the group." }
        }
    }
    foreach ($row in $rows) {
        if ($row.state -ceq 'replaced') { continue }
        foreach ($one in (Get-Links $row)) { if ($decisionOf[$one] -and $decisionOf[$one] -cne $row.id) { "$($row.id) leads to $one, which names $($decisionOf[$one]): one decision fixes a word; replace the other, or link this one elsewhere." } }
    }
}

# ---- the contract tables ----
# A contract table is a class of the contracts with a list of rows.
function Get-ContractTables {
    return @(foreach ($table in @(Get-ChildItem -LiteralPath (Join-Path $placeRoot $placeKinds[0].Folder) -Filter '*.cs' -ErrorAction SilentlyContinue)) {
        if ([IO.File]::ReadAllText($table.FullName) -cmatch 'public static (readonly )?IReadOnlyList<\w+> \w+( \{ get; \})? =[^>]') { $table.BaseName }
    })
}

# A table of JSON beside the register, or $null where it is not there.
function Read-Beside([string]$Name) {
    $path = Join-Path $placeRoot $Name
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { return $null }
    return [IO.File]::ReadAllText($path, [Text.Encoding]::UTF8) | ConvertFrom-Json
}

# Each contract table with its rows: those an approved decision names, or which name one, and those left; and the decision
# that approved the table whole, where the contracts of rules.json say one. The judge of the core holds the rows that are
# left by name (the law row-decided, tools\Core\waiting.json), so they are only printed here.
function Get-TableCounts {
    $linked = @{}
    foreach ($row in $rows) { if ($row.state -ceq 'approved') { foreach ($one in (Get-Links $row)) { $linked[$one] = $true } } }
    $wholeBy = @{}
    foreach ($contract in @((Read-Beside 'docs/axKit/rules.json').contracts | Where-Object { $null -ne $_ })) {
        $by = @($contract.decisions | Where-Object { $_ -and $byId.ContainsKey("$_") -and $byId["$_"].state -ceq 'approved' })
        if ($by.Count -gt 0) { foreach ($name in @($contract.files)) { if (@($contract.since) -cnotcontains $name) { $wholeBy["$name"] = $by -join ', ' } } }
    }
    return @(foreach ($name in @(Sort-Ordinal @(Get-ContractTables))) {
        $of = Read-PlaceFile $placeKinds[0] $name
        $left = @(foreach ($rowId in $of.get_Keys()) {
            if ($linked["${name}:$rowId"]) { continue }
            if (@([regex]::Matches($of[$rowId], '"(D-[0-9]+)"') | Where-Object { $byId.ContainsKey($_.Groups[1].Value) -and $byId[$_.Groups[1].Value].state -ceq 'approved' }).Count -eq 0) { $rowId }
        })
        [pscustomobject]@{ Name = $name; Rows = $of.get_Count(); Left = $left; Whole = "$($wholeBy[$name])" }
    })
}

# ---- the places of what is held ----
# The files the words of a place name, each with where it stands; '' for one that is not there.
$fileEnding = '\.(?:md|json|cs|ps1|csproj|props)\b'
# A path that starts at a drive or at the root, or goes up with "..": no place of this repository.
$outsidePath = "(?:\b[A-Za-z]:[\\/]|(?<![\w.])[\\/])[\w./\\-]*$fileEnding|[\w./\\-]*\.\.[\\/][\w./\\-]*$fileEnding"
function Get-FilesNamed([string]$Said) {
    $outside = @([regex]::Matches($Said, $outsidePath) | ForEach-Object { $_.Value } | Select-Object -Unique)
    $Said = [regex]::Replace($Said, $outsidePath, ' ')
    $folders = '', 'docs/axKit/', 'docs/axKit/apps-of-6/', 'spec/', 'src/AxKit.Core/', 'src/AxKit.Core/Contracts/', 'tools/', 'docs/'
    $names = @([regex]::Matches($Said, "(?<![\w/.-])[A-Za-z0-9_][\w./\\-]*$fileEnding") | ForEach-Object { $_.Value.Replace('\', '/') })
    if ($Said -cmatch '\bSPEC\b(?!\.md)') { $names += 'docs/axKit/SPEC.md' }
    $names += @([regex]::Matches($Said, '(?<![\w/])[A-Z]\w+Table\b(?!\.cs)') | ForEach-Object { "$($placeKinds[0].Folder)/$($_.Value).cs" })
    return @(foreach ($name in $outside) { [pscustomobject]@{ Name = $name; At = ''; Outside = $true } }) + @(foreach ($name in @($names | Select-Object -Unique)) {
        $at = @($folders | ForEach-Object { "$_$name" } | Where-Object { Test-Path -LiteralPath (Join-Path $placeRoot $_) -PathType Leaf })
        [pscustomobject]@{ Name = $name; At = $(if ($at.Count -gt 0) { $at[0] } else { '' }); Outside = $false }
    })
}

# Whether the words name, beside a file, what of it: a heading, a numbered paragraph, or the id of a row or of a thing in
# the code, that the file has.
$fileTexts = @{}
function Test-Anchored([string]$At, [string]$Said) {
    if (-not $fileTexts.ContainsKey($At)) { $fileTexts[$At] = [IO.File]::ReadAllText((Join-Path $placeRoot $At), [Text.Encoding]::UTF8).Replace("`r`n", "`n") }
    $source = $fileTexts[$At]
    $rest = [regex]::Replace($Said, "[\w./\\-]*$fileEnding|\b[A-Z]\w+Table\b", ' ')
    $has = { param([string]$Word) $source -cmatch "(?<![\w-])$([regex]::Escape($Word))(?![\w-])" }
    foreach ($found in [regex]::Matches($rest, '\b[A-Z]{1,4}-?\d+(?:\.\d+)*[a-z]?\b')) { if (& $has $found.Value) { return $true } }
    if ($At.EndsWith('.md')) {
        foreach ($found in [regex]::Matches($source, '(?m)^#+[ \t]+(.+?)[ \t]*$')) {
            foreach ($heading in $found.Groups[1].Value, ($found.Groups[1].Value -replace '^\d[\d.]*\s+', '')) {
                if ($heading.Length -gt 3 -and $rest -cmatch "(?<!\w)$([regex]::Escape($heading))(?!\w)") { return $true }
            }
        }
        foreach ($found in [regex]::Matches($rest, '\b(?:sections?|rules?|entry|step|point|row) (\d+(?:\.\d+)*|[A-Z])\b')) { if ($source -cmatch "(?m)^[\s#*-]*$([regex]::Escape($found.Groups[1].Value))(?![\w])") { return $true } }
        return $false
    }
    foreach ($found in [regex]::Matches($rest, '-?[A-Za-z]\w*(?:[.-]\w+)*')) {
        $word = $found.Value
        if ($word -cmatch '[a-z][A-Z]|\w[._-]\w|\d|^-[A-Z]') { if (& $has $word.TrimStart('-')) { return $true } }
        elseif ($source -cmatch "new\((?:\w+\.)?$([regex]::Escape($word))[,)]|""id""\s*:\s*""$([regex]::Escape($word))""") { return $true }
    }
    return $false
}

# What the words of a place lack, or ''.
function Get-PlaceLack([string]$Said) {
    $named = @(Get-FilesNamed $Said)
    if ($named.Count -eq 0) { return 'names no file' }
    $outside = @($named | Where-Object { $_.Outside })
    if ($outside.Count -gt 0) { return "names $($outside[0].Name), a path that leads out of the repository" }
    $gone = @($named | Where-Object { -not $_.At })
    if ($gone.Count -gt 0) { return "names $(@($gone | ForEach-Object { $_.Name }) -join ', '), which is not there" }
    if ($Said -match '\blines?\s+[0-9]') { return 'leans on a line number, which moves' }
    if (@($named | Where-Object { Test-Anchored $_.At $Said }).Count -eq 0) { return 'names a file alone, with no heading and no id that it has' }
    return ''
}

# The approved rows called held, or not checked, each with its links, whether a rule, a word or a row of a table names it,
# what the words of its place lack ('' for nothing) and whether it waits by name: under the law decision-held of the core,
# or under the kind place of tools\Core\gaps.json. Without words a link or the row that names it is the place.
$gapsName = 'tools/Core/gaps.json'
function Get-PlacesWaiting { return @((Read-Beside $gapsName).gaps | Where-Object { "$($_.kind)" -ceq 'place' } | ForEach-Object { $_.ids }) }
function Get-HeldRows {
    $namedBack = @{}
    foreach ($file in 'docs/axKit/rules.json', 'docs/axKit/security.json') { foreach ($rule in @((Read-Beside $file).rules)) { foreach ($one in @($rule.decisions)) { if ($one) { $namedBack["$one"] = $true } } } }
    foreach ($name in @(Get-ContractTables)) { foreach ($said in (Read-PlaceFile $placeKinds[0] $name).get_Values()) { foreach ($found in [regex]::Matches($said, '"(D-[0-9]+)"')) { $namedBack[$found.Groups[1].Value] = $true } } }
    $waiting = @{}
    foreach ($group in @((Read-Beside 'tools/Core/waiting.json').rows | Where-Object { $_.law -ceq 'decision-held' })) { foreach ($one in $group.ids) { $waiting["$one"] = $true } }
    foreach ($one in @(Get-PlacesWaiting)) { $waiting["decision $one"] = $true }
    return @(foreach ($row in $rows) {
        if ($row.state -cne 'approved' -or "$($row.held)" -ceq 'no') { continue }
        $loose = @(Get-Links $row).Count -eq 0
        $lack = if (-not "$($row.where)".Trim() -and (-not $loose -or $namedBack[$row.id])) { '' } else { Get-PlaceLack "$($row.where)" }
        [pscustomobject]@{ Row = $row; Loose = $loose; Named = [bool]$namedBack[$row.id]; Lack = $lack; Waits = [bool]$waiting["decision $($row.id)"] }
    })
}
function Get-HeldWithoutLink { return @(Get-HeldRows | Where-Object { $_.Loose -and -not $_.Named -and ('yes', 'part') -ccontains "$($_.Row.held)" }) }
function Get-PlaceFaults {
    $lacking = @{}
    foreach ($one in @(Get-HeldRows | Where-Object { $_.Lack })) {
        $lacking[$one.Row.id] = $true
        if (-not $one.Waits) { "$($one.Row.id) is called $(if ($one.Row.held -ceq 'not checked') { 'not checked' } else { 'held' })$(if ($one.Loose) { ' and has no link' }), and its place ('$($one.Row.where)') $($one.Lack): link it (-Link $($one.Row.id) -To <place>), or name the file and its heading." }
    }
    foreach ($id in @(Get-PlacesWaiting)) { if (-not $lacking[$id]) { "$id waits in $gapsName under the kind place, and its place lacks nothing now: take it out there." } }
}

# The links the words of a place would make: a table of the contracts as it is named with a row, a page with a heading.
function Get-LinksMeant([string]$Said) {
    $links = @(foreach ($found in [regex]::Matches($Said, '\b([A-Z]\w+Table)(?:\.cs)?(?:,|:| \()?\s*([A-Z]\w+)')) { "$($found.Groups[1].Value):$($found.Groups[2].Value)" })
    foreach ($file in @(Get-FilesNamed $Said | Where-Object { $_.At -match '\.md$' })) {
        $link = if ($file.At.StartsWith('docs/axKit/')) { $file.At.Substring(11) } elseif ($file.At.StartsWith('spec/')) { $file.At } else { continue }
        $kindOf = if ($link.StartsWith('spec/')) { $placeKinds[4] } else { $placeKinds[2] }
        $headings = Read-PlaceFile $kindOf ($link -replace '^spec/', '')
        $links += @($headings.get_Keys() | Where-Object { $_.Length -gt 3 -and $Said -cmatch "(?<=[,;] )$([regex]::Escape($_))(?![\w])" } | ForEach-Object { "$link#$_" })
    }
    return @($links | Where-Object { $null -ne (Get-Place $_) } | Select-Object -Unique)
}

# ---- the signposts ----
$signpostMembers = 'question', 'also', 'tags', 'to'
function Get-Signs { return @($register.signposts | Where-Object { $null -ne $_ }) }

# The file or folder a signpost leads to, whole; '' where nothing is there. A script's may end in its option.
function Get-WholePlace([string]$Given) {
    if ($Given -cmatch '^[A-Z][A-Za-z]+$') { $Given = "$($placeKinds[0].Folder)/$Given$($placeKinds[0].Ending)" }
    $Given = [regex]::Replace($Given, '(?<=\.ps1) -[A-Z][A-Za-z]*$', '')
    if ($Given -cnotmatch '^[A-Za-z0-9.][A-Za-z0-9/.-]*$' -or $Given.Contains('..')) { return '' }
    foreach ($at in "$($placeKinds[1].Folder)/$Given", $Given) { if (Test-Path -LiteralPath (Join-Path $placeRoot $at)) { return $at } }
    return ''
}

function Get-SignpostFaults {
    $signs = @(Get-Signs)
    if ($signs.Count -eq 0) { return }
    $ledTo = @{}
    $asked = @{}
    $number = 0
    foreach ($sign in $signs) {
        $number++
        $name = "Signpost $number, to '$($sign.to)',"
        if (($sign.PSObject.Properties.Name -join ' ') -cne ($signpostMembers -join ' ')) { "$name has the members $($sign.PSObject.Properties.Name -join ', '): they are $($signpostMembers -join ', '), in this order."; continue }
        if (-not "$($sign.question)".Trim()) { "$name asks nothing: write its question." }
        elseif ($asked["$($sign.question)"]) { "$name asks what another asks: one of them goes." }
        $asked["$($sign.question)"] = $true
        if ($sign.also -isnot [Array] -or $sign.tags -isnot [Array]) { "$name has an 'also' or 'tags' that is no list: write [] or a list." }
        if (@($sign.tags).Count -eq 0) { "$name has no tag: give it at least one of the list at the top." }
        foreach ($one in $sign.tags) { if (-not $tagWords.ContainsKey("$one")) { "$name has the tag '$one', which the list at the top does not have: -Tags prints the list." } }
        $at = Get-WholePlace "$($sign.to)"
        if ($at) { $ledTo[$at] = $true } else { "$name leads to nothing that is there: name a table, a page or a file." }
    }
    foreach ($table in @(Get-ContractTables)) { if (-not $ledTo["$($placeKinds[0].Folder)/$table.cs"]) { "No signpost leads to ${table}: a contract table has one (-SignpostsFile)." } }
    # A file of the specification may have its folder's.
    $specFolder = Join-Path $placeRoot 'spec'
    foreach ($file in @(Get-ChildItem -LiteralPath $specFolder -Recurse -File -ErrorAction SilentlyContinue)) {
        $at = 'spec' + $file.FullName.Substring($specFolder.Length).Replace('\', '/')
        $above = $at
        while ($above -and -not $ledTo[$above]) { $above = if ($above.Contains('/')) { $above.Substring(0, $above.LastIndexOf('/')) } else { '' } }
        if (-not $above) { "No signpost leads to ${at}: a file of the specification has one (-SignpostsFile)." }
    }
}

# The signposts that fit a search, the best first: the way of asking most like it, by the weight of the words both have
# over that of the words each has. A word weighs the more, the fewer signposts have it. Without words, those of the tags.
function Get-FittingSigns([string[]]$Asked, [string[]]$OfTags) {
    $signs = @(Get-Signs)
    $mine = @((Get-WordCounts ($Asked -join ' ') '' '').Keys)
    $ways = @{}
    $signsWith = @{}
    for ($index = 0; $index -lt $signs.Count; $index++) {
        $ways[$index] = @(foreach ($way in @($signs[$index].question) + @($signs[$index].also)) { , @((Get-WordCounts "$way" '' '').Keys) })
        foreach ($word in @($ways[$index] | ForEach-Object { $_ } | Select-Object -Unique)) { $signsWith[$word] = 1 + $signsWith[$word] }
    }
    $weigh = { param($Some) $sum = 0.0; foreach ($word in $Some) { $sum += [Math]::Pow([Math]::Log(($signs.Count + 1) / [Math]::Max(1, [int]$signsWith[$word])), 2) }; $sum }
    $myLength = & $weigh $mine
    $scored = @(for ($index = 0; $index -lt $signs.Count; $index++) {
        if (@($OfTags | Where-Object { $signs[$index].tags -cnotcontains $_ }).Count -gt 0) { continue }
        $best = if ($Asked.Count -eq 0) { 1.0 } else { 0.0 }
        foreach ($way in $ways[$index]) {
            $shared = @($way | Where-Object { $mine -ccontains $_ })
            if ($shared.Count -eq 0) { continue }
            # Half by how alike the two are, half by how much of the way of asking the search has: a longer search fits too.
            $both = & $weigh $shared
            $length = & $weigh $way
            $best = [Math]::Max($best, ($both / [Math]::Sqrt($myLength * $length) + $both / $length) / 2)
        }
        if ($best -ge $leastFit) { [pscustomobject]@{ Sign = $signs[$index]; Key = '{0:0.000000} {1:D4}' -f $best, (9999 - $index) } }
    })
    $sorted = @(Sort-Ordinal $scored { $_.Key })
    [Array]::Reverse($sorted)
    return @($sorted | Select-Object -First $mostSignposts | ForEach-Object { $_.Sign })
}

function Write-Sign($Sign) { Write-Output "Look in: $($Sign.to). $($Sign.question)" }

# ---- the rows by their words ----
# Every row with its counted words, and how many rows hold each word where it counts.
$rowWords = @{}
$rowsWith = @{}
# Of a search: what may be said in more ways than one, each way as its stems.
$alikeStems = @{}
function Read-RowWords {
    foreach ($row in $rows) {
        $counts = Get-RowCounts $row
        # What may be said in more ways than one is there where one of its ways is, whole.
        foreach ($said in $alikeStems.Keys) {
            foreach ($way in $alikeStems[$said]) {
                $least = 3
                foreach ($word in $way) { $least = if ($null -eq $counts[$word]) { -1 } else { [Math]::Min($least, $counts[$word]) }; if ($least -lt 0) { break } }
                if ($least -ge 0 -and ($null -eq $counts[$said] -or $counts[$said] -lt $least)) { $counts[$said] = $least }
            }
        }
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
    $withMore = @("$namesKnown$besideMember ", "$namesKnown$askedMember ", "$namesKnown$besideMember $askedMember ")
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
        if ($namesFound -cne $namesKnown -and $withMore -cnotcontains $namesFound) {
            $found = @($entry.PSObject.Properties.Name)
            foreach ($member in $found) { if ($members -cnotcontains $member -and $besideMember, $askedMember -cnotcontains $member) { "$name has the member '$member', which no row has: take it out." } }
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
        if ($null -ne $entry.$askedMember -and -not [DateTime]::TryParseExact("$($entry.$askedMember)", 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::None, [ref]$day)) { "$name has '$($entry.$askedMember)' under asked: write the day of the maintainer's yes as 2027-01-31." }
        elseif ("$($entry.$askedMember)" -gt [DateTime]::Now.ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture)) { "$name has '$($entry.$askedMember)' under asked, a day that is still to come: write the day the maintainer said yes." }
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
        # What was the maintainer's word is replaced by a later one.
        $yesOfNext = if ($after -and $ById.ContainsKey($after) -and ("$($entry.whose)" -ceq 'maintainer' -or "$($entry.basis)" -ceq 'said')) { "$($ById[$after].$askedMember)" } else { '' }
        if ($yesOfNext -and "$($entry.date)" -and $yesOfNext -lt "$($entry.date)") { "$after has '$yesOfNext' under asked, before the day of ${name}, $($entry.date), which it replaces: a yes to change it comes after it." }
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

# The commits the register and the tables are compared with, each once: HEAD, and the one it shares with origin/main.
$shared = $false
function Get-ComparedCommits {
    return @(@(foreach ($asked in @(, @('rev-parse', '--verify', '--quiet', 'HEAD')) + @(, @('merge-base', 'HEAD', 'origin/main'))) {
        $answered = Invoke-Git $asked
        if ($answered.Code -eq 0) { $answered.Text.Trim(); if ($asked[0] -ceq 'merge-base') { $script:shared = $true } }
    }) | Select-Object -Unique)
}

# The rows of the contract tables that a decision leads to and that say something else than at a commit, while no decision
# linked with the row is new, approved since or linked anew. A row without a decision, and every row against a new
# decision alone, is the judge's (the law row-same of tools\Core).
function Get-TableFaults([string[]]$Commits) {
    $leadTo = @{}
    foreach ($row in $rows) { if ($row.state -ceq 'approved') { foreach ($one in (Get-Links $row)) { $leadTo[$one] = @($leadTo[$one] | Where-Object { $_ }) + $row } } }
    $said = @{}
    foreach ($commit in $Commits) {
        $wasLines = $null
        $differ = Invoke-Git @('diff', '--name-only', '--relative', $commit, '--', $placeKinds[0].Folder) $placeRoot
        foreach ($path in @($differ.Text.Split([char]10) | ForEach-Object { $_.Trim() } | Where-Object { $_.EndsWith('.cs') })) {
            $then = Invoke-Git @('show', "${commit}:./$path") $placeRoot
            $name = [IO.Path]::GetFileNameWithoutExtension($path)
            $now = Read-PlaceFile $placeKinds[0] $name
            if ($then.Code -ne 0 -or $null -eq $now) { continue }
            $was = Read-TableRows $then.Text.Replace("`r`n", "`n")
            foreach ($rowId in $was.get_Keys()) {
                $place = "${name}:$rowId"
                if ($said[$place] -or -not $leadTo[$place] -or -not $now.ContainsKey($rowId) -or $now[$rowId] -ceq $was[$rowId]) { continue }
                if ($null -eq $wasLines) { $wasLines = Get-RowLines (Invoke-Git @('show', "${commit}:./$(Split-Path -Leaf $registerPath)")).Text.Split([char]10) }
                $decided = @(foreach ($row in $leadTo[$place]) {
                    if (-not $wasLines.ContainsKey($row.id)) { $row.id; continue }
                    $before = $wasLines[$row.id] | ConvertFrom-Json
                    if ($before.state -cne $row.state -or @(Get-Links $before) -cnotcontains $place) { $row.id }
                })
                if ($decided.Count -gt 0) { continue }
                $said[$place] = $true
                "$place says something else than at $($commit.Substring(0, 8)), and $(@($leadTo[$place] | ForEach-Object { $_.id }) -join ' and '), which it holds, did not change: put the row back, or add the decision that changed it, linked with the row (-Add -Replaces <id> -Link $place)."
            }
        }
    }
}

# What changed since the committed file and may not: a line for each row. Only the rows whose line differs are read.
function Get-CommitFaults([string[]]$Commits) {
    $nowLines = $null
    $leaf = Split-Path -Leaf $registerPath
    $said = @{}
    foreach ($commit in $Commits) {
        $committed = Invoke-Git @('show', "${commit}:./$leaf")
        if ($committed.Code -ne 0 -or $committed.Text.Replace("`r`n", "`n") -ceq $text.Replace("`r`n", "`n")) { continue }
        $at = $commit.Substring(0, 8)
        if ($null -eq $nowLines) { $nowLines = Get-RowLines $lines }
        $wasLines = Get-RowLines $committed.Text.Split([char]10)
        $faults = @(
            $wasNext = [regex]::Match($committed.Text, '"next"\s*:\s*([0-9]+)')
            $firstFree = if ($wasNext.Success) { [int]$wasNext.Groups[1].Value } else { 0 }
            if ([long]"0$($register.next)" -lt $firstFree) { "$registerName has the next $($register.next), and it was $firstFree at $($at): it never goes back." }
            if (@(Get-Signs).Count -eq 0 -and $committed.Text -match '"signposts"\s*:\s*\[\s*\{') { "$registerName has no signposts, and it had them at $($at): put the list back (-SignpostsFile)." }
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
                if ($was.state -ceq 'approved' -and $now.state -ceq 'replaced') {
                    $by = $byId["$($now.replacedBy)"]
                    # The yes of an older row was to another change.
                    if ($null -ne $by -and (-not "$($by.$askedMember)" -or $wasLines.ContainsKey($by.id))) { "$wasId was approved at $at, and $($by.id) took its place without the maintainer's recorded yes$(if ($wasLines.ContainsKey($by.id)) { ', since it was there before' }): ask in a question that shows the old words and the new ones, then write the day of the yes in $($by.id), ""asked"": ""<yyyy-mm-dd>"", its last member (-Add -Replaces writes it from -AskedOn)." }
                }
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
    Read-WordTable
    $commits = @(Get-ComparedCommits)
    $faults = @(Get-FileFaults) + @(Get-WordFaults) + @(Get-SignpostFaults) + @(Get-PlaceFaults) + @(Get-CommitFaults $commits) + @(Get-TableFaults $commits)
    if ($commits.Count -eq 0) { Write-Host 'Not compared: git gives no commit here, so a decision or a contract row that changed is not seen.' }
    elseif (-not $shared) { Write-Host 'Compared with HEAD alone: there is no commit here that it shares with origin/main, so what HEAD itself changed is not seen.' }
    if ($faults.Count -gt 0) {
        $faults | ForEach-Object { Write-Host "decisions: $_" }
        Write-Host "decisions: $($faults.Count) fault(s) in $registerName."
        exit 1
    }
    Write-Host "The register of decisions holds. $countLine"
    $waiting = @($rows | Where-Object { $_.state -ceq 'approved' -and $_.held -ceq 'yes' -and $_.home.StartsWith('contract:') -and @(Get-Links $_).Count -eq 0 }).Count
    if ($waiting -gt 0) { Write-Host "$waiting rows wait for their link." }
    $tables = @(Get-TableCounts)
    $left = 0
    foreach ($table in $tables) { $left += $table.Left.Count }
    if ($left -gt 0) { Write-Host "$left rows of $($tables.Count) contract tables are named by no approved decision (-LooseRows)." }
    $undecided = @($wordRows | Where-Object { -not $_.Decision })
    if ($undecided.Count -gt 0) {
        $linked = @{}
        foreach ($row in $rows) { if ($row.state -cne 'replaced') { foreach ($one in (Get-Links $row)) { $linked[$one] = $row.id } } }
        $written = @($undecided | Where-Object { $linked["WordTable:$($_.Id)"] } | ForEach-Object { "$($_.Id) $($linked["WordTable:$($_.Id)"])" })
        Write-Host "$($undecided.Count) words of WordTable name no decision yet$(if ($written.Count -gt 0) { '; written for: ' + ($written -join ', ') })."
    }
    if (@(Get-Signs).Count -eq 0) { Write-Host 'The signposts are not there yet: -SignpostsFile <file.json> puts them in place.' }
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
    if ("$($Row.$askedMember)") { $parts += "`"$askedMember`": $(ConvertTo-Quoted $Row.$askedMember)" }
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

# The list in a JSON file that was given.
function Read-GivenList([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { Stop-Usage "there is no file $Path." }
    try { return @(([IO.File]::ReadAllText((Resolve-Path -LiteralPath $Path).ProviderPath, [Text.Encoding]::UTF8) | ConvertFrom-Json) | ForEach-Object { $_ }) }
    catch { Stop-Refused "$Path does not parse as JSON." }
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

if (($Add -or $Held -or $Retag -or $Link -or $LinksFile -or $Unlink -or $Confirm -or $Begin -or $SignpostsFile) -and @($Words | Where-Object { $_ }).Count -gt 0) { Stop-Usage "these words belong to no option: $($Words -join ' '). Put each text in quotes." }
if (($Replaces -or $Beside -or $BesideWhy -or $AskedOn -or $EntryFile) -and -not $Add) { Stop-Usage '-Replaces, -AskedOn, -Beside, -BesideWhy and -EntryFile go with -Add.' }
if ($To -and (-not $Link -or $Add)) { Stop-Usage '-To goes with -Link D-n; with -Add give the places to -Link.' }
if ($Begin) {
    Stop-InWorktree
    $wrong = @(Get-FileFaults) + @(Get-SignpostFaults)
    if ($wrong.Count -gt 0) { Stop-Refused $wrong }
    [void](New-Item -ItemType Directory -Force -Path $registerFolder)
    # A copy that overwrites nothing, should the register have come in the meantime.
    [IO.File]::Copy($readPath, $registerPath, $false)
    Write-Host "decisions: $registerName is in place. $countLine"
    exit 0
}
if ($SignpostsFile) {
    Stop-InWorktree
    $signs = @(Read-GivenList $SignpostsFile)
    if ($signs.Count -eq 0) { Stop-Refused "$SignpostsFile holds no signpost." }
    $newLines = @('  "signposts": [') + @(for ($index = 0; $index -lt $signs.Count; $index++) {
        $parts = @(foreach ($member in $signs[$index].PSObject.Properties) {
            "$(ConvertTo-Quoted $member.Name): $(if ($member.Value -is [Array]) { '[' + (@($member.Value | ForEach-Object { ConvertTo-Quoted "$_" }) -join ', ') + ']' } else { ConvertTo-Quoted "$($member.Value)" })"
        })
        '    {' + ($parts -join ', ') + '}' + $(if ($index -lt $signs.Count - 1) { ',' })
    }) + '  ],'
    # In place of the list that is there, or before the decisions.
    $from = -1
    for ($index = 0; $lines[$index] -notmatch '^\s*"decisions"\s*:'; $index++) { if ($lines[$index] -match '^\s*"signposts"\s*:') { $from = $index } }
    if ($from -ge 0) { $lines.RemoveRange($from, $index - $from); $index = $from }
    $lines.InsertRange($index, [string[]]$newLines)
    $text = $lines -join $eol
    $register = $text | ConvertFrom-Json
    $wrong = @(Get-FileFaults | Where-Object { -not $_.Contains($deadLink) }) + @(Get-SignpostFaults)
    if ($wrong.Count -gt 0) { Stop-Refused $wrong }
    Save-Register
    Write-Host "decisions: $($signs.Count) signposts are in place."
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
    $lack = Get-PlaceLack $Where.Trim()
    if ($lack) { Stop-Refused "the place '$($Where.Trim())' ${lack}: name the file and its heading, or link the place (-Link $wanted -To <place>)." }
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
    $fields ='topic', 'area', 'question', 'answer', 'link', 'why', 'whose', 'basis', 'date', 'home', 'weight', 'where', 'related', 'tags', 'replaces', 'beside', $askedMember
    $given = @()
    if ($EntryFile) {
        if ("$Topic$Area$Question$Answer$Link$Why$Whose$Basis$Date$HomeKind$Weight$Where$Tag$Replaces$Beside$BesideWhy$AskedOn") { Stop-Usage 'give the decision by -EntryFile or by the options, not by both.' }
        $given = @(Read-GivenList $EntryFile)
        if ($given.Count -eq 0) { Stop-Refused "$EntryFile holds no decision." }
    } else {
        if ((@(Get-Ids $Beside).Count -gt 0) -ne [bool]$BesideWhy.Trim()) { Stop-Usage '-Beside D-n and -BesideWhy <why both hold> go together.' }
        $given = @([pscustomobject]@{ topic = $Topic; area = $Area; question = $Question; answer = $Answer; link = $Link; why = $Why; whose = $Whose; basis = $Basis; date = $Date; home = $HomeKind; weight = $Weight; where = $Where; tags = $Tag; replaces = $Replaces; asked = $AskedOn
            beside = @(Get-Ids $Beside | ForEach-Object { [pscustomobject]@{ id = $_; why = $BesideWhy.Trim() } }) })
    }

    Read-RowWords
    $problems = @()
    $unanswered = @()
    $toAsk = @()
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
        $yes = "$($entry.$askedMember)".Trim()
        $turned = @($olderIds | Where-Object { $byId.ContainsKey($_) -and $byId[$_].state -ceq 'approved' })
        if ($yes -and $turned.Count -eq 0) { $problems += "the decision '$($made.topic)' has the day of a yes and replaces no approved row: take the day out (-AskedOn)."; continue }
        if ($yes) { $made | Add-Member -NotePropertyName $askedMember -NotePropertyValue $yes }
        elseif ($ofMaintainer) { foreach ($one in $turned) { $toAsk += [pscustomobject]@{ Old = "$one says now: $(Get-Said $byId[$one])"; New = "$($made.topic) would say: $(Get-Said $made)" } } }
        $lack = if ($made.where) { Get-PlaceLack $made.where } else { '' }
        if ($lack) { $problems += "the place '$($made.where)' of '$($made.topic)' ${lack}: name the file and its heading, or link the place." }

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
        if ($toAsk.Count -eq 0) { exit 2 }
    }
    if ($toAsk.Count -gt 0) {
        Write-Output 'Ask the maintainer first, in a question that shows the old words and the new ones:'
        foreach ($one in $toAsk) { Write-Output $one.Old; Write-Output $one.New }
        Write-Host 'decisions: nothing was written. An approved decision changes on a recorded yes alone: after it, the same call with -AskedOn <yyyy-mm-dd>, the day of the yes ("asked" in a file of entries).'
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

if ($Signposts) {
    if (@(Get-Signs).Count -eq 0) { Write-Output 'No signposts are there yet.' }
    foreach ($sign in @(Get-Signs)) { Write-Sign $sign }
    exit 0
}

if ($LooseRows) {
    $allRows = 0
    $allLeft = 0
    $afterWhole = 0
    foreach ($table in @(Get-TableCounts)) {
        $allRows += $table.Rows
        $allLeft += $table.Left.Count
        if (-not $table.Whole) { $afterWhole += $table.Left.Count }
        Write-Output "$($table.Name), $($table.Rows) rows, $($table.Left.Count) left$(if ($table.Left.Count -gt 0) { if ($table.Whole) { "; the table was approved whole by $($table.Whole)" } else { '; no decision approved the table whole' } })$(if ($table.Left.Count -gt 0) { ": $($table.Left -join ', ')" })"
    }
    Write-Output "$allLeft of $allRows rows are named by no approved decision; without the tables approved whole, $afterWhole. A row that came after its table was approved is not told apart."
    exit 0
}

if ($LoosePlaces) {
    $loose = @(Get-HeldWithoutLink)
    foreach ($one in $loose) {
        $meant = @(Get-LinksMeant "$($one.Row.where)")
        Write-Output "$($one.Row.id), $($one.Row.held): $(if ($one.Lack) { "$($one.Lack)" } else { 'no link, and its words name a file that is there' })$(if ($meant.Count -gt 0) { "; could link: $($meant -join ', ')" }). Where: $($one.Row.where)"
    }
    Write-Output "$($loose.Count) decisions are called held and have no link."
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
    # The last commit with the old program whole holds both, once it has its tag.
    if (-not $PSBoundParameters.ContainsKey('OldCommit') -and -not $PSBoundParameters.ContainsKey('OldChatCommit') -and (Invoke-Git @('rev-parse', '--verify', '--quiet', "refs/tags/$oldTag")).Code -eq 0) {
        $sources = @(@{ Commit = $oldTag; Paths = @(':(top)src', ':(top)docs', ':(top,glob)*.md') })
    }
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
if ($each.Count -eq 0 -and $askedTags.Count -eq 0 -and -not $Area -and -not $State) { Stop-Usage 'say the words to search for, or -Tag, -Tags, -Area, -State, -Id, -Unheld, -Count, -Signposts, -LooseRows, -LoosePlaces, -Old, -Add, -Held, -Retag, -Link, -LinksFile, -Unlink, -Confirm, -Begin, -SignpostsFile or -Check; the header says each.' }

# A row as it is shown: the one that stands for it, unless the replaced ones themselves are asked for.
function Get-Shown($Row) { if ($State -ceq 'replaced') { return $Row } else { return Get-Standing $Row } }
function Test-Wanted($Row) {
    if ($State -and $Row.state -cne $State) { return $false }
    foreach ($one in $askedTags) { if ($Row.tags -cnotcontains $one) { return $false } }
    return (-not $Area) -or (Test-HoldsAll "$($Row.area)" (Get-Each $Area))
}

# The words asked for: those compared by stem, and those with a sign in them, looked for as they are written.
$asWritten = @($each | Where-Object { $_ -match '[^A-Za-z0-9.,;:?!''"()]' })
$plain = @((@($each | Where-Object { $asWritten -cnotcontains $_ }) -join ' ') -split '[^A-Za-z0-9]+' | Where-Object { $_ })
$signsShown = @(if ($plain.Count -gt 0 -or ($each.Count -eq 0 -and $askedTags.Count -gt 0)) { Get-FittingSigns $plain $askedTags })
Read-WordTable
$leads = Get-WordLeads $plain
foreach ($said in $leads.Alike.Keys) { $alikeStems[$said] = @(foreach ($way in $leads.Alike[$said]) { $stems = @((Get-WordCounts $way '' '').Keys); if ($stems.Count -gt 0) { , $stems } }) }
$compared = @((Get-WordCounts ($leads.Rest -join ' ') '' '').Keys) + @($alikeStems.Keys)
foreach ($sign in $signsShown) { Write-Sign $sign }
$leads.Lines
if ($each.Count -gt 0 -and $compared.Count -eq 0 -and $asWritten.Count -eq 0) { Stop-Usage 'these words are in every row: give one that says what it is about.' }
if ($compared.Count -gt 0) {
    # From here on only the words of the rows that may be one of those asked for are worked out.
    $startsAsked = @{}
    foreach ($word in @($compared | Where-Object { -not $alikeStems.ContainsKey($_) }) + @($alikeStems.Values | ForEach-Object { $_ } | ForEach-Object { $_ })) { foreach ($start in @($word.Substring(0, 2)) + @($groupStarts[$word])) { if ($start) { $startsAsked[$start] = $true } } }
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
# A near row is no answer, so it does not stop these lines; nor does an approved one, which ends the search.
if ($each.Count -gt 0 -and ('candidate', 'replaced') -cnotcontains $State -and @($hits | Where-Object { $_.state -ceq 'approved' }).Count -eq 0) {
    Write-Output "No approved decision holds these words. Before a question to the maintainer, search as $whenNoAnswer says:"
    Write-Output "the old program stands whole at the tag $oldTag, .\tools\decisions.ps1 -Old <words>."
}
exit 0
