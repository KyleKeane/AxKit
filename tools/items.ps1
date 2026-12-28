<#
.SYNOPSIS
  The items of a list of the private management repository, read, found by words of their titles, changed and
  written, for the scripts that work on them: tools\item-of-commit.ps1 (the commit marks its item), tools\item.ps1
  (an item is written, noted and finished), tools\outside-report.ps1 and tools\reports-check.ps1. One way of
  reading, naming and writing an item, in one place.

.DESCRIPTION
  Dot-source it. The files are of the lists' one shape (docs/axTask/forms-framework.md section 13): an item is one
  JSON object of names and values with "schema", the link to its list's list.json, which says which fields the
  list's items have, in which order and of which type ("item fields").

  Get-ListItems <folder> gives every item of the list: its Title, its File and its Document (the file's JSON as
  read). A file that does not read, or that is no item (it names no "schema"), is passed over; list.json is the
  list's own. Find-ListItems <items> <words> gives the items whose title holds the words, without regard to case;
  when exactly one title is the words and nothing more, that item alone. The caller refuses none and several;
  Get-SeveralRefusal <found> <words> [<noun>] [<part>] gives the words of the refusal of several (an empty text for
  one or none), the same in each script that names an item by words.

  Get-FileStem <title> gives the file name a title gives (AxKit.Core ItemFiles.FileStem). Get-KeyLevels <key> gives
  the levels a key names (Details.Link: Details and Link; AxKit.Core ItemChange.Levels). Get-PlainValue <value>
  gives a value as a text (AxKit.Core FieldTypes.PlainText): a list or an object as its JSON.

  Get-ItemValue <document> <name> gives a value by its name, without regard to case; $null when the item holds
  none. Set-ItemValue <document> <name> <value> [<config>] gives the document with the value set: a name the item
  holds keeps its place; a new one is put where the list's configuration has its field, as axTask puts it, and
  last when the configuration does not name it. Get-ListConfig <folder> gives the list's list.json, or $null.
  New-ListItem <title> <config> gives a new item: the link, the Title, then each field of the configuration with
  the value a new item starts with. Save-ListItem <file> <document> writes a file as axTask writes it
  (ConvertTo-ListJson: one member a line, two spaces, Windows line ends, UTF-8 without a byte order mark), so that
  a file reads the same whoever wrote it last.

  The asks of the maintainer (docs/axKit/working-process.md section 4) are a list of the same shape, the folder "asks"
  beside the priorities: one item per step only he takes, its Item the full title of the priorities item it belongs to.
  Get-AsksFolder <priorities folder> gives that folder; Get-OpenAsks <priorities folder> the asks not done, the oldest
  first (by Asked, then by the sentence); Get-AskDays <ask> how many days ago it was asked (-1 without a date it
  reads); Get-OpenStepsRefusal <priorities folder> <item title> the one refusal of an item's Done while an ask names
  it, or an empty text. tools\item.ps1 done and tools\item-of-commit.ps1's "Item done:" both refuse with it.

  A list for a project's work (docs/axTask/SPEC.md section 5a) has the fields Order, Next step, Waits on and Outcome,
  read by tools\item.ps1 and tools\open-work.ps1 alike: Get-AskStep <kind> is the Next step an ask of that kind puts on
  its item (Decision: Your decision; Hearing: Your hearing; Command and Other: Your step), Test-MaintainerStep <step>
  whether a Next step is one of those three, the maintainer's. A link between items is a path from the folder of the
  item that holds it (docs/axKit/item-apps.md IA-D3; AxTask.Core ItemFolder.LinkTo and Resolve, in these words):
  Get-LinkPath <from item> <to item> writes one, Resolve-ItemLink <from item> <link> gives the full path it names, or
  $null for a link that is empty, not a text, or not relative (security rule SR-65).

  Its field Stage (a choice whose options, in their order, are the order of the work, read from list.json and never
  typed in a script): Get-StageField <config> gives the field, or $null; Get-StageRank <field> <document> an item's
  place among the options, -1 for none. Get-OrderFaults <every item> <config> <the open items checked> gives the
  checks of the order of work, one sentence each: an open item without a Stage in a release one of whose open items
  holds one; an open item waiting on an open item of a later stage; a Next step Build while the item waited on is
  open; two open items of one stage with the same Order; and, where the list has the field Tags, the fifth: an open
  item of 6.1 to 6.5 whose tags are not one kind, one place (a unit tag of its own stage, #carried, or the kind #gate)
  and flags of the closed list (Get-TagFaults). tools\item.ps1 plan (and its -Check) and tools\open-work.ps1
  -Release print them alike.

  The plan's tags (sequencing pass one of 2026-12-25, section 3; the item "the commit hook holds the order of work"):
  a closed list of fourteen words and one pattern, in this file alone. Get-KindTags gives the eight kinds of work
  (exactly one on every open item of 6: it names what closes the item), Get-FlagTags the six flags (none, one or
  several); a unit tag is #unit-<stage>-<n>, its stage the first word of a Stage option without its full stops (Get-StageCode:
  "3.a commands, menus and keys" gives 3a, "3.0 before layer a" 30). Get-ItemTags <document> gives the words of an
  item's field Tags in lower case, each once; Test-ItemTag <document> <tag> whether it holds one; Get-UnitTags and
  Get-KindTag its unit tags and its first kind. Get-TagFaults <config> <the open items checked> gives the fifth check's
  sentences. Get-FreedLines <every item> <config> <the closed item's file> gives the lines of the open items that waited on
  an item now closed, each with its kind tag and its Next step, as tools\item.ps1 done and the commit hook's "Item done:"
  print them. Get-GateRefusal <list folder> <item> <config> <tools folder> asks tools\trace.ps1 -Gate <its stage> for an
  item tagged #gate, and gives the refusal of its Done while the stage may not close (the gate item itself, open until
  this Done, is not counted); an empty text when it may, and for an item that is no gate.

  The phases of 6 (docs/axKit/plan.md; the tooling plan of 2026-12-25): Test-PhaseRelease <release> says whether a
  release is one of 6.1 to 6.5, whose items say their Stage, their Component and when they are done. When an item is
  done is a line of its Notes that starts "Done when:"; Get-DoneWhenLines <notes> gives each such line's words, the
  first first, none for notes without one. Get-WorkedOpenItems <items> <commit messages> gives the open items the
  messages' "Item:" lines work on, each once with its first Done when line, for tools\push-check.ps1. Get-NextFreeOrder <items> <config> <stage> gives the Order a new item of
  the stage takes: one more than the highest whole Order of the stage's open items, 1 for a stage without one.

  The lists' one lock: every write of a list (tools\item.ps1's writing forms; any other writer that dot-sources this
  file) takes one named lock first, so that two writers take turns and never read and write one item at once. It is a
  mutex of Windows in the session's own namespace, named from the folder that holds the lists (the management
  repository: the priorities, the asks, the outside reports and the Archive take one lock together), so that lists in
  another folder (a test's, a trial copy's) have a lock of their own. Get-ListLockName <list folder> gives the name;
  Enter-ListLock <list folder> [<seconds>] takes it and gives it, after one line "Waiting: ..." when another writer
  holds it, or $null when that writer kept it for the seconds (120); Exit-ListLock <lock> frees it. A lock its writer
  never freed (the process ended) is taken as free. The same thread may take it again inside its own write.

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\items.ps1
#>

function Get-ListItems([string]$Lists) {
    $items = @()
    foreach ($file in Get-ChildItem -LiteralPath $Lists -Filter *.json) {
        if ($file.Name -eq 'list.json') { continue }
        try {
            $document = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
        } catch {
            continue
        }
        if ($null -eq $document -or -not "$(Get-ItemValue $document 'schema')".Trim()) { continue }
        $title = Get-ItemValue $document 'Title'
        if (-not $title) { $title = $file.BaseName }
        $items += [pscustomobject]@{ Title = "$title"; File = $file.FullName; Document = $document }
    }
    return $items
}

function Find-ListItems($Items, [string]$Words) {
    $found = @($Items | Where-Object { $_.Title.IndexOf($Words, [StringComparison]::OrdinalIgnoreCase) -ge 0 })
    $exact = @($found | Where-Object { $_.Title -ieq $Words })
    if ($exact.Count -eq 1) { $found = $exact }
    return $found
}

# The item lines of a commit message ("Item: <words>" and "Item done: <words>"), each as Done and Words: the one
# reading of them, for tools\item-of-commit.ps1 (the hook) and tools\open-work.ps1 (the items a commit already names).
function Get-CommitItemLines([string[]]$MessageLines) {
    $named = @()
    foreach ($line in $MessageLines) {
        if ($line -match '^\s*Item( done)?:\s*(.+?)\s*$') {
            $named += [pscustomobject]@{ Done = [bool]$Matches[1]; Words = $Matches[2] }
        }
    }
    return $named
}

# The open items that commit messages work on ("Item: <words>", never "Item: none" and never "Item done:", which
# closes its item), each once, in the order first named, with the first Done when line of its notes ('' without one):
# tools\push-check.ps1 says them at a push, so that an item whose work is finished is closed in the same turn (the
# coordinator's friction 4 of 2026-12-26: two finished items stayed open until the stage gate found them).
function Get-WorkedOpenItems($Items, [string[]]$Messages) {
    $seen = @{}
    $worked = @()
    foreach ($message in @($Messages)) {
        foreach ($one in @(Get-CommitItemLines ("$message" -split "`r?`n"))) {
            if ($one.Done -or $one.Words -match '^none\b') { continue }
            $found = @(Find-ListItems $Items $one.Words.TrimEnd('.'))
            if ($found.Count -ne 1 -or $seen.ContainsKey($found[0].File)) { continue }
            $seen[$found[0].File] = $true
            if (Get-ItemValue $found[0].Document 'Done') { continue }
            $doneWhen = @(Get-DoneWhenLines "$(Get-ItemValue $found[0].Document 'Notes')")
            $worked += [pscustomobject]@{ Title = $found[0].Title; DoneWhen = $(if ($doneWhen.Count -gt 0) { $doneWhen[0] } else { '' }) }
        }
    }
    return $worked
}

# The titles nearest to words that found none (a refusal of words that name no item is otherwise followed by a search
# by hand; measured 2026-11-25: eight of them): the few that share the most words with them, as one line.
function Get-NearestTitles($Items, [string]$Words, [int]$Count = 3) {
    $wanted = @($Words.ToLowerInvariant() -split '[^a-z0-9]+' | Where-Object { $_.Length -gt 2 })
    $scored = foreach ($item in $Items) {
        $have = @($item.Title.ToLowerInvariant() -split '[^a-z0-9]+')
        $shared = @($wanted | Where-Object { $have -contains $_ }).Count
        if ($shared -gt 0) { [pscustomobject]@{ Title = $item.Title; Shared = $shared } }
    }
    $nearest = @($scored | Sort-Object -Property @{ Expression = 'Shared'; Descending = $true }, Title | Select-Object -First $Count | ForEach-Object { $_.Title })
    if ($nearest.Count -eq 0) { return '' }
    return ' The nearest titles: ' + ($nearest -join '; ') + '.'
}

# The refusal of words that name several items: their count and the first six titles; an empty text when they name
# one or none. $Noun and $Part say what the list holds and which of its words name one ("open asks", "sentence").
function Get-SeveralRefusal($Found, [string]$Words, [string]$Noun = 'items', [string]$Part = 'title') {
    $all = @($Found)
    if ($all.Count -le 1) { return '' }
    $titles = ($all | Select-Object -First 6 | ForEach-Object { '    ' + $_.Title }) -join "`n"
    return "'$Words' names $($all.Count) $Noun; use more of the ${Part}:`n$titles"
}

# The file name a title gives: AxKit.Core ItemFiles.FileStem, in this script's words. A device name of Windows (CON,
# COM1 and the rest) is written with an underscore in front.
function Get-FileStem([string]$Of) {
    $invalid = [IO.Path]::GetInvalidFileNameChars()
    $chars = $Of.Trim().ToCharArray() | ForEach-Object { if ($invalid -contains $_ -or [char]::IsControl($_)) { ' ' } else { $_ } }
    $stem = ((-join $chars) -split ' ' | Where-Object { $_ }) -join ' '
    $stem = $stem.TrimEnd('.', ' ')
    if ($stem.Length -gt 120) { $stem = $stem.Substring(0, 120).TrimEnd('.', ' ') }
    $devices = @('CON', 'PRN', 'AUX', 'NUL') + (1..9 | ForEach-Object { "COM$_"; "LPT$_" })
    if ($devices -contains $stem.Split('.')[0].TrimEnd()) { $stem = '_' + $stem }
    if ($stem.Length -eq 0) { return 'Untitled' }
    return $stem
}

# The levels a key names, the field's title first (AxKit.Core ItemChange.Levels, in this script's words): Details.Link
# gives Details and Link, v1..2 gives v1.2; $null for a key with an empty level.
function Get-KeyLevels([string]$Key) {
    $levels = New-Object System.Collections.Generic.List[string]
    $level = New-Object System.Text.StringBuilder
    for ($i = 0; $i -lt $Key.Length; $i++) {
        if ($Key[$i] -cne [char]'.') { [void]$level.Append($Key[$i]); continue }
        if ($i + 1 -lt $Key.Length -and $Key[$i + 1] -ceq [char]'.') { [void]$level.Append('.'); $i++; continue }
        $levels.Add($level.ToString())
        [void]$level.Clear()
    }
    $levels.Add($level.ToString())
    if ($levels.Count -gt 1 -and @($levels | Where-Object { $_.Length -eq 0 }).Count -gt 0) { return $null }
    return , $levels.ToArray()
}

# A value as a text (AxKit.Core FieldTypes.PlainText, in this script's words): a text itself, true and false, a number
# as written, nothing as empty, a list or an object as its JSON.
function Get-PlainValue($Held) {
    if ($null -eq $Held) { return '' }
    if ($Held -is [string]) { return $Held }
    if ($Held -is [bool]) { return "$Held".ToLowerInvariant() }
    if ($Held -is [pscustomobject] -or $Held -is [array]) { return (ConvertTo-Json -InputObject $Held -Compress -Depth 20) }
    if ($Held -is [System.IConvertible]) { return ([System.IConvertible]$Held).ToString([Globalization.CultureInfo]::InvariantCulture) }
    return "$Held"
}

function Get-ItemValue($Document, [string]$Name) {
    if ($null -eq $Document) { return $null }
    $property = $Document.PSObject.Properties[$Name]
    if ($null -eq $property) { return $null }
    return $property.Value
}

function Test-ItemValue($Document, [string]$Name) {
    return ($null -ne $Document) -and ($null -ne $Document.PSObject.Properties[$Name])
}

function Get-ListConfig([string]$Lists) {
    $file = Join-Path $Lists 'list.json'
    if (-not (Test-Path -LiteralPath $file)) { return $null }
    try {
        $config = Get-Content -LiteralPath $file -Raw -Encoding UTF8 | ConvertFrom-Json
    } catch {
        return $null
    }
    if ($null -eq $config -or "$($config.format)" -ne 'axkit-list 2') { return $null }
    return $config
}

# Whether the list is written in axTask's earlier format (its list.json says "axkit-list 1"), which these scripts do
# not read: axTask converts it (docs/axTask/forms-framework.md AF-13.6), and a script says so instead of finding no item.
function Test-EarlierList([string]$Lists) {
    $file = Join-Path $Lists 'list.json'
    if (-not (Test-Path -LiteralPath $file)) { return $false }
    try {
        return "$((Get-Content -LiteralPath $file -Raw -Encoding UTF8 | ConvertFrom-Json).format)" -eq 'axkit-list 1'
    } catch {
        return $false
    }
}

# The titles of the configuration's item fields, in its order.
function Get-ItemFieldTitles($Config) {
    if ($null -eq $Config) { return @() }
    return @(@($Config.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" } | ForEach-Object { "$($_.title)" })
}

function Set-ItemValue($Document, [string]$Name, $Value, $Config) {
    if (Test-ItemValue $Document $Name) {
        $Document.PSObject.Properties[$Name].Value = $Value
        return $Document
    }

    # A new name: where the configuration has its field, after the link, the Title and the fields before it that
    # the item holds (AxKit.Core FlatItem.With, in this script's words); last when the configuration does not name it.
    $titles = @(Get-ItemFieldTitles $Config)
    $index = -1
    $spelled = $Name
    for ($i = 0; $i -lt $titles.Count; $i++) { if ($titles[$i] -ieq $Name) { $index = $i; $spelled = $titles[$i]; break } }
    $names = @($Document.PSObject.Properties | ForEach-Object { $_.Name })
    $at = $names.Count
    if ($index -ge 0) {
        $at = 0
        for ($position = 0; $position -lt $names.Count; $position++) {
            $member = $names[$position]
            $before = -1
            for ($i = 0; $i -lt $titles.Count; $i++) { if ($titles[$i] -ieq $member) { $before = $i; break } }
            if ($member -ceq 'schema' -or $member -ieq 'Title' -or ($before -ge 0 -and $before -lt $index)) { $at = $position + 1 }
        }
    }

    $ordered = [ordered]@{}
    for ($position = 0; $position -le $names.Count; $position++) {
        if ($position -eq $at) { $ordered[$spelled] = $Value }
        if ($position -lt $names.Count) { $ordered[$names[$position]] = $Document.PSObject.Properties[$names[$position]].Value }
    }
    return [pscustomobject]$ordered
}

function New-ListItem([string]$Title, $Config) {
    $ordered = [ordered]@{ schema = 'list.json'; Title = $Title }
    foreach ($field in @($Config.'item fields')) {
        if ($null -eq $field -or -not "$($field.title)") { continue }
        if ("$($field.title)" -ieq 'Title' -or "$($field.title)" -ieq 'schema') { continue }
        $start = $field.value
        if ($null -eq $start) { $start = if ("$($field.type)" -eq 'check') { $false } else { '' } }
        $ordered["$($field.title)"] = $start
    }
    return [pscustomobject]$ordered
}

# JSON as axTask writes it (System.Text.Json, indented, the relaxed escaping): a text with only the quote, the
# backslash and the control characters escaped, so that a file is read by a person as it is written.
function ConvertTo-ListJsonText([string]$Text) {
    $builder = New-Object System.Text.StringBuilder
    [void]$builder.Append('"')
    foreach ($character in $Text.ToCharArray()) {
        $code = [int]$character
        if ($character -eq '"') { [void]$builder.Append('\"') }
        elseif ($character -eq '\') { [void]$builder.Append('\\') }
        elseif ($code -eq 10) { [void]$builder.Append('\n') }
        elseif ($code -eq 13) { [void]$builder.Append('\r') }
        elseif ($code -eq 9) { [void]$builder.Append('\t') }
        elseif ($code -lt 32) { [void]$builder.Append('\u' + $code.ToString('X4')) }
        else { [void]$builder.Append($character) }
    }
    [void]$builder.Append('"')
    return $builder.ToString()
}

function ConvertTo-ListJsonNode($Value, [string]$Indent) {
    if ($null -eq $Value) { return 'null' }
    if ($Value -is [bool]) { if ($Value) { return 'true' } else { return 'false' } }
    if ($Value -is [string]) { return ConvertTo-ListJsonText $Value }
    if ($Value -is [int] -or $Value -is [long] -or $Value -is [double] -or $Value -is [decimal] -or $Value -is [single]) {
        return ([System.IConvertible]$Value).ToString([System.Globalization.CultureInfo]::InvariantCulture)
    }
    # PowerShell 7 reads a text that looks like a date and a time as one; written back in the lists' own form.
    if ($Value -is [datetime]) {
        $form = if ($Value.Second -eq 0) { "yyyy-MM-dd'T'HH:mm" } else { "yyyy-MM-dd'T'HH:mm:ss" }
        return ConvertTo-ListJsonText $Value.ToString($form, [System.Globalization.CultureInfo]::InvariantCulture)
    }

    $inner = $Indent + '  '
    $newline = "`r`n"
    if ($Value -is [System.Collections.IDictionary]) {
        $members = @($Value.Keys | ForEach-Object { (ConvertTo-ListJsonText "$_") + ': ' + (ConvertTo-ListJsonNode $Value[$_] $inner) })
        if ($members.Count -eq 0) { return '{}' }
        return '{' + $newline + $inner + ($members -join (',' + $newline + $inner)) + $newline + $Indent + '}'
    }
    if ($Value -is [System.Management.Automation.PSCustomObject]) {
        $members = @($Value.PSObject.Properties | ForEach-Object { (ConvertTo-ListJsonText $_.Name) + ': ' + (ConvertTo-ListJsonNode $_.Value $inner) })
        if ($members.Count -eq 0) { return '{}' }
        return '{' + $newline + $inner + ($members -join (',' + $newline + $inner)) + $newline + $Indent + '}'
    }
    if ($Value -is [System.Collections.IEnumerable]) {
        $entries = @($Value | ForEach-Object { ConvertTo-ListJsonNode $_ $inner })
        if ($entries.Count -eq 0) { return '[]' }
        return '[' + $newline + $inner + ($entries -join (',' + $newline + $inner)) + $newline + $Indent + ']'
    }
    return ConvertTo-ListJsonText "$Value"
}

function ConvertTo-ListJson($Document) {
    return (ConvertTo-ListJsonNode $Document '') + "`r`n"
}

function Save-ListItem([string]$File, $Document) {
    [System.IO.File]::WriteAllText($File, (ConvertTo-ListJson $Document), (New-Object System.Text.UTF8Encoding($false)))
}

# ---- The asks of the maintainer: the list "asks" beside the priorities (the maintainer's ask of 2026-12-03) ----

function Get-AsksFolder([string]$Lists) {
    return Join-Path (Split-Path $Lists -Parent) 'asks'
}

# The asks not done, the oldest first: by Asked (yyyy-MM-dd sorts as its days), then by the sentence, in the
# characters' own order, so that two runs and two PowerShells give one order.
function Get-OpenAsks([string]$Lists) {
    $folder = Get-AsksFolder $Lists
    if (-not (Test-Path -LiteralPath $folder)) { return @() }
    $open = [object[]]@(Get-ListItems $folder | Where-Object { -not (Get-ItemValue $_.Document 'Done') })
    if ($open.Count -lt 2) { return $open }
    $keys = [string[]]@($open | ForEach-Object { "$(Get-ItemValue $_.Document 'Asked')" + "`t" + $_.Title })
    # An index array is sorted beside the keys, never the objects themselves: PowerShell may hand .NET a copy of an
    # array of its own objects, so that the keys would come back sorted and the items as they were.
    $order = [int[]]@(0..($open.Count - 1))
    [Array]::Sort($keys, $order, [StringComparer]::OrdinalIgnoreCase)
    return [object[]]@($order | ForEach-Object { $open[$_] })
}

function Get-AskDays($Ask) {
    $asked = [datetime]::MinValue
    if (-not [datetime]::TryParseExact("$(Get-ItemValue $Ask.Document 'Asked')".Trim(), 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::None, [ref]$asked)) {
        return -1
    }
    return [int]((Get-Date).Date - $asked.Date).TotalDays
}

# The one refusal of an item's Done while a step of the maintainer's is open for it: an ask whose Item is the item's
# title, case aside. An empty text when none is open (and when there is no asks list beside the priorities).
function Get-OpenStepsRefusal([string]$Lists, [string]$ItemTitle) {
    $steps = @(Get-OpenAsks $Lists | Where-Object { "$(Get-ItemValue $_.Document 'Item')".Trim() -ieq $ItemTitle.Trim() })
    if ($steps.Count -eq 0) { return '' }
    $sentences = ($steps | ForEach-Object { $_.Title.Trim().TrimEnd('.') }) -join '; '
    return "Not marked done: $($steps.Count) step(s) of the maintainer's are open for it: $sentences. When a step is done, write it with tools\item.ps1 answered -Ask ... -How ...; a step that is no longer needed is answered with -How 'not needed: <why>'."
}

# ---- A list for a project's work: Order, Next step, Waits on, Outcome (docs/axTask/SPEC.md section 5a) ----

# The Next step an open ask of the maintainer's puts on its item, by the ask's Kind.
function Get-AskStep([string]$Kind) {
    switch ($Kind.Trim()) {
        'Decision' { return 'Your decision' }
        'Hearing' { return 'Your hearing' }
        default { return 'Your step' }
    }
}

# Whether a Next step is one of the maintainer's three, which an open ask of his stands behind.
function Test-MaintainerStep([string]$Step) {
    return @('Your decision', 'Your hearing', 'Your step') -contains "$Step".Trim()
}

# A link's path: from the folder of the item that holds it to the other item's file, with forward slashes.
function Get-LinkPath([string]$FromItem, [string]$ToItem) {
    $fromParts = @([IO.Path]::GetFullPath((Split-Path $FromItem -Parent)).TrimEnd('\').Split('\'))
    $toParts = @([IO.Path]::GetFullPath($ToItem).Split('\'))
    $same = 0
    while ($same -lt $fromParts.Count -and $same -lt ($toParts.Count - 1) -and $fromParts[$same] -ieq $toParts[$same]) { $same++ }
    $parts = @()
    for ($i = $same; $i -lt $fromParts.Count; $i++) { $parts += '..' }
    $parts += @($toParts[$same..($toParts.Count - 1)])
    return $parts -join '/'
}

# The full path a link names from the item that holds it; $null for an empty link, one that is no text, and one that
# is not relative (a whole path, a drive, a server), which is never followed (security rule SR-65).
function Resolve-ItemLink([string]$FromItem, $Link) {
    if ($Link -isnot [string]) { return $null }
    $text = $Link.Trim()
    if (-not $text -or $text.Contains(':') -or $text.StartsWith('/') -or $text.StartsWith('\')) { return $null }
    return [IO.Path]::GetFullPath((Join-Path (Split-Path $FromItem -Parent) $text.Replace('/', '\')))
}

# ---- The Stage of an item: the order of the work (docs/axTask/SPEC.md section 5a; the maintainer, 2026-12-25) ----

# The list's field Stage, a choice whose options, in their order, are the order of the work; $null where it has none.
function Get-StageField($Config) {
    if ($null -eq $Config) { return $null }
    return @(@($Config.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq 'Stage' -and "$($_.type)" -eq 'choice' }) | Select-Object -First 1
}

# An item's place in the order of the stages: the place of its Stage among the field's options, the first 0; -1 for no
# Stage, a value that is none of the options, and a list without the field.
function Get-StageRank($StageField, $Document) {
    if ($null -eq $StageField) { return -1 }
    $held = "$(Get-ItemValue $Document "$($StageField.title)")".Trim()
    if (-not $held) { return -1 }
    $offered = @(@($StageField.options) | Where-Object { $null -ne $_ } | ForEach-Object { "$_" })
    for ($i = 0; $i -lt $offered.Count; $i++) { if ($offered[$i] -ieq $held) { return $i } }
    return -1
}

# A field's value of an item as a trimmed text, by the field of the list's configuration; empty where the list has no
# such field.
function Get-FieldText($Document, $FieldOfList) {
    if ($null -eq $FieldOfList) { return '' }
    return "$(Get-ItemValue $Document "$($FieldOfList.title)")".Trim()
}

# The checks of the order of work, over the open items given ($Selected), among every item of the list ($Items, where
# the item a Waits on names is found): (1) an open item without a Stage in a release that has stages, that is, a
# release one of whose open items holds a Stage; (2) an open item whose Waits on names an open item of a later stage;
# (3) an open item whose Next step is Build while the item its Waits on names is open; (4) two open items or more of
# one stage with the same Order. One sentence each, "<what>: <title>", the checks in that order and each in the order
# of the items given; each check only where the list has its fields. tools\item.ps1 plan and tools\open-work.ps1
# -Release print them, and tools\item.ps1 plan -Check ends with 1 while one is there.
function Get-OrderFaults($Items, $Config, $Selected) {
    if ($null -eq $Config) { return @() }
    $fieldOf = @{}
    foreach ($wanted in 'Release', 'Order', 'Next step', 'Waits on') {
        $fieldOf[$wanted] = @(@($Config.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq $wanted }) | Select-Object -First 1
    }
    $stageField = Get-StageField $Config
    $every = @($Items)
    $chosen = @($Selected)
    $open = @($every | Where-Object { -not [bool](Get-ItemValue $_.Document 'Done') })
    $stages = @(if ($null -ne $stageField) { @($stageField.options) | Where-Object { $null -ne $_ } | ForEach-Object { "$_" } })
    $faults = New-Object System.Collections.Generic.List[string]

    # The open item each chosen one waits on, by its file; an item that is not there, or done, is none.
    $awaitedOf = @{}
    if ($null -ne $fieldOf['Waits on']) {
        foreach ($one in $chosen) {
            $target = Resolve-ItemLink $one.File (Get-ItemValue $one.Document "$($fieldOf['Waits on'].title)")
            if (-not $target) { continue }
            $awaited = @($open | Where-Object { $_.File -ieq $target }) | Select-Object -First 1
            if ($null -ne $awaited) { $awaitedOf[$one.File] = $awaited }
        }
    }

    # (1) A release has stages when one of its open items holds a Stage.
    if ($null -ne $stageField -and $null -ne $fieldOf['Release']) {
        $staged = @{}
        foreach ($one in $open) {
            if ((Get-StageRank $stageField $one.Document) -ge 0) { $staged[(Get-FieldText $one.Document $fieldOf['Release']).ToLowerInvariant()] = $true }
        }
        foreach ($one in $chosen) {
            if ((Get-StageRank $stageField $one.Document) -ge 0) { continue }
            $release = Get-FieldText $one.Document $fieldOf['Release']
            if (-not $release -or -not $staged.ContainsKey($release.ToLowerInvariant())) { continue }
            $held = Get-FieldText $one.Document $stageField
            if ($held) { $faults.Add("Stage $held is none of the field's options, and release $release has stages: $($one.Title)") }
            else { $faults.Add("No Stage, and release $release has stages: $($one.Title)") }
        }
    }

    # (2) The order is wrong: it waits on an open item of a later stage.
    if ($null -ne $stageField) {
        foreach ($one in $chosen) {
            if (-not $awaitedOf.ContainsKey($one.File)) { continue }
            $own = Get-StageRank $stageField $one.Document
            $theirs = Get-StageRank $stageField $awaitedOf[$one.File].Document
            if ($own -ge 0 -and $theirs -gt $own) { $faults.Add("Waits on an open item of the later stage $($stages[$theirs]): $($one.Title)") }
        }
    }

    # (3) Build while what it waits on is open.
    if ($null -ne $fieldOf['Next step']) {
        foreach ($one in $chosen) {
            if ((Get-FieldText $one.Document $fieldOf['Next step']) -ine 'Build' -or -not $awaitedOf.ContainsKey($one.File)) { continue }
            $faults.Add("Next step Build while the item it waits on is open: $($one.Title)")
        }
    }

    # (4) One Order twice in a stage: the items of each stage and Order, in the order given, said once at the first.
    if ($null -ne $stageField -and $null -ne $fieldOf['Order']) {
        $invariant = [Globalization.CultureInfo]::InvariantCulture
        $groups = [ordered]@{}
        foreach ($one in $chosen) {
            $rank = Get-StageRank $stageField $one.Document
            $number = [decimal]0
            if ($rank -lt 0 -or -not [decimal]::TryParse((Get-PlainValue (Get-ItemValue $one.Document "$($fieldOf['Order'].title)")).Trim(), [Globalization.NumberStyles]::Float, $invariant, [ref]$number)) { continue }
            $key = "$rank`t" + $number.ToString('0.############################', $invariant)
            if (-not $groups.Contains($key)) { $groups[$key] = New-Object System.Collections.Generic.List[object] }
            $groups[$key].Add($one)
        }
        foreach ($key in $groups.Keys) {
            $members = $groups[$key]
            if ($members.Count -lt 2) { continue }
            $parts = $key.Split("`t")
            $faults.Add("Order $($parts[1]) held by $($members.Count) items of stage $($stages[[int]$parts[0]]): $(($members | ForEach-Object { $_.Title }) -join '; ')")
        }
    }

    # (5) The tags of the open items of 6 held to the closed list.
    foreach ($sentence in @(Get-TagFaults $Config $chosen)) { $faults.Add($sentence) }
    return [string[]]$faults.ToArray()
}

# ---- The plan's tags: a closed list (sequencing pass one of 2026-12-25, section 3) ----

# The kinds of work, exactly one on every open item of 6: what closes the item. A design closes with a page; a table
# (documents and data, with the check that holds it) with no line of an app's code; a build changes code or tools; a
# rename moves files or names, nothing he hears changes; a measure closes with a finding; a decision with his answer
# alone; a hearing with his ear alone; a gate is the close of a stage.
function Get-KindTags {
    return @('#design', '#table', '#build', '#rename', '#measure', '#decision', '#hearing', '#gate')
}

# The flags, none, one or several. critical-path: the gate of its stage stays shut while it is open. parallel: it may
# be worked before its stage opens, or beside the stage's serial work (its files are disjoint). solo: while it is in
# hand, nobody else changes src. carried: it spans stages and is staged again at each gate, no builder's unit. trust:
# read a second time in full before it is pushed. private: its reasons stay in the private list.
function Get-FlagTags {
    return @('#critical-path', '#parallel', '#solo', '#carried', '#trust', '#private')
}

# The words of an item's field Tags, in lower case, each once, in their order (blanks, commas and semicolons part
# them); none for an item without tags. The caller takes them with @( ).
function Get-ItemTags($Document) {
    $seen = New-Object System.Collections.Generic.List[string]
    foreach ($word in ((Get-PlainValue (Get-ItemValue $Document 'Tags')) -split '[\s,;]+')) {
        $tag = $word.Trim().ToLowerInvariant()
        if ($tag -and -not $seen.Contains($tag)) { $seen.Add($tag) }
    }
    return [string[]]$seen.ToArray()
}

function Test-ItemTag($Document, [string]$Tag) {
    return @(Get-ItemTags $Document) -contains $Tag.Trim().ToLowerInvariant()
}

# The unit tags an item holds (#unit-<stage>-<n>), in their order; the caller takes them with @( ).
function Get-UnitTags($Document) {
    return [string[]]@(Get-ItemTags $Document | Where-Object { $_ -match '^#unit-' })
}

# An item's first kind tag, or an empty text.
function Get-KindTag($Document) {
    $kinds = Get-KindTags
    $first = @(Get-ItemTags $Document | Where-Object { $kinds -contains $_ }) | Select-Object -First 1
    return "$first"
}

# The stage a unit tag writes: the first word of the Stage option without its full stops, in lower case.
function Get-StageCode([string]$Stage) {
    return "$Stage".Trim().Split(' ')[0].Replace('.', '').ToLowerInvariant()
}

# The fifth check of the order of work, over the open items given of the releases 6.1 to 6.5, where the list has the
# field Tags: exactly one kind tag; exactly one place, that is one unit tag, #carried, or the kind #gate; no tag
# outside the closed list (a unit tag is #unit-<the stage of a Stage option>-<a number>, and for an item that holds a
# Stage, of its own stage). One sentence each, in the order of the items given.
function Get-TagFaults($Config, $Selected) {
    $faults = New-Object System.Collections.Generic.List[string]
    if ($null -eq $Config) { return [string[]]$faults.ToArray() }
    $tagsField = @(@($Config.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq 'Tags' }) | Select-Object -First 1
    if ($null -eq $tagsField) { return [string[]]$faults.ToArray() }
    $releaseField = @(@($Config.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq 'Release' }) | Select-Object -First 1
    $stageField = Get-StageField $Config
    $codes = @(if ($null -ne $stageField) { @($stageField.options) | Where-Object { $null -ne $_ } | ForEach-Object { Get-StageCode "$_" } })
    $kinds = Get-KindTags
    $flags = Get-FlagTags
    foreach ($one in @($Selected)) {
        if ([bool](Get-ItemValue $one.Document 'Done')) { continue }
        if (-not (Test-PhaseRelease (Get-FieldText $one.Document $releaseField))) { continue }
        $tags = @(Get-ItemTags $one.Document)
        $ownStage = Get-FieldText $one.Document $stageField
        $ownCode = if ($ownStage -and (Get-StageRank $stageField $one.Document) -ge 0) { Get-StageCode $ownStage } else { '' }

        $ofKind = @($tags | Where-Object { $kinds -contains $_ })
        if ($ofKind.Count -eq 0) { $faults.Add("No kind tag (one of $($kinds -join ', ')): $($one.Title)") }
        elseif ($ofKind.Count -gt 1) { $faults.Add("More than one kind tag ($($ofKind -join ', ')): $($one.Title)") }

        $units = @($tags | Where-Object { $_ -match '^#unit-' })
        $places = @($units) + @($tags | Where-Object { $_ -eq '#carried' -or $_ -eq '#gate' })
        if ($places.Count -eq 0) { $faults.Add("No unit tag, #carried or #gate: $($one.Title)") }
        elseif ($places.Count -gt 1) { $faults.Add("More than one of a unit tag, #carried and #gate ($($places -join ', ')): $($one.Title)") }

        $outside = @($tags | Where-Object {
                if ($kinds -contains $_ -or $flags -contains $_) { return $false }
                if ($_ -notmatch '^#unit-([0-9a-z]+)-[1-9][0-9]*$') { return $true }
                return ($codes.Count -gt 0 -and $codes -notcontains $Matches[1])
            })
        if ($outside.Count -gt 0) { $faults.Add("Tag outside the closed list ($($outside -join ', ')): $($one.Title)") }

        if ($ownCode) {
            foreach ($unit in @($units | Where-Object { $outside -notcontains $_ -and $_ -notmatch ('^#unit-' + [regex]::Escape($ownCode) + '-') })) {
                $faults.Add("Unit tag $unit is not of its stage $ownStage (#unit-$ownCode-<n>): $($one.Title)")
            }
        }
    }
    return [string[]]$faults.ToArray()
}

# The lines of the open items that waited on an item now closed (its file): nothing open stands before them, and each
# says its kind tag and its Next step where it has them, so that its Next step is set from its kind. One line each,
# "Waited on it, now free (#build, Next step Waits): <title>", in the order of the list's files.
function Get-FreedLines($Items, $Config, [string]$ClosedFile) {
    $lines = New-Object System.Collections.Generic.List[string]
    $waitsField = @(@($Config.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq 'Waits on' }) | Select-Object -First 1
    if ($null -eq $waitsField) { return [string[]]$lines.ToArray() }
    $nextField = @(@($Config.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq 'Next step' }) | Select-Object -First 1
    foreach ($one in @($Items | Where-Object { -not (Get-ItemValue $_.Document 'Done') })) {
        $awaited = Resolve-ItemLink $one.File (Get-ItemValue $one.Document "$($waitsField.title)")
        if (-not $awaited -or $awaited -ine $ClosedFile) { continue }
        $said = @()
        $kind = Get-KindTag $one.Document
        if ($kind) { $said += $kind }
        $stepHeld = Get-FieldText $one.Document $nextField
        if ($stepHeld) { $said += "$($nextField.title) $stepHeld" }
        $lines.Add("Waited on it, now free$(if ($said.Count -gt 0) { ' (' + ($said -join ', ') + ')' }): $($one.Title)")
    }
    return [string[]]$lines.ToArray()
}

# A gate item closes only when its stage may close: tools\trace.ps1 -Gate <its Stage> asked over the list, the gate
# item itself not counted (it stays open until this Done). The refusal, one fault a line, or an empty text when the
# stage may close and for an item that is not tagged #gate. $Tools is the folder of trace.ps1 (the caller's own).
function Get-GateRefusal([string]$Lists, $Item, $Config, [string]$Tools) {
    if (-not (Test-ItemTag $Item.Document '#gate')) { return '' }
    $stage = Get-FieldText $Item.Document (Get-StageField $Config)
    if (-not $stage) { return "Not marked done: '$($Item.Title)' is tagged #gate and holds no Stage, so tools\trace.ps1 -Gate cannot ask whether its stage may close. Give it its Stage first." }
    $powershell = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
    # What trace.ps1 writes on its error stream must not end the caller under Stop (Windows PowerShell 5.1).
    $ErrorActionPreference = 'Continue'
    $said = @(& $powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $Tools 'trace.ps1') -Gate $stage -Lists $Lists 2>&1 | ForEach-Object { "$_" })
    $code = $LASTEXITCODE
    if ($code -eq 0) { return '' }
    $itself = "Open in stage ${stage}: $($Item.Title)"
    $faults = @($said | Where-Object { $_.Trim() -and -not $_.StartsWith('trace: ') -and $_.Trim() -ine $itself })
    if ($code -eq 1 -and $faults.Count -eq 0) { return '' }
    if ($faults.Count -eq 0) { $faults = @($said | Where-Object { $_.Trim() }) }
    if ($faults.Count -eq 0) { $faults = @("tools\trace.ps1 ended with $code") }
    return "Not marked done: '$($Item.Title)' is tagged #gate, and tools\trace.ps1 -Gate $stage says its stage may not close yet:`n" + (($faults | ForEach-Object { '    ' + $_.Trim() }) -join "`n")
}

# ---- The phases of 6: an item's Stage, Component and when it is done (the tooling plan of 2026-12-25, unit 4) ----

# Whether a release is one of the five phases of 6, whose items need a Stage, a Component and a "Done when".
function Test-PhaseRelease([string]$Release) {
    return @('6.1', '6.2', '6.3', '6.4', '6.5') -contains "$Release".Trim()
}

# The words of each line of the notes that starts "Done when:" (case aside, blanks before it allowed), the first first;
# none where no such line holds words. The caller takes them with @( ).
function Get-DoneWhenLines([string]$Notes) {
    foreach ($line in ("$Notes" -split "`r?`n")) {
        if ($line -match '^\s*Done when:\s*(\S.*?)\s*$') { $Matches[1] }
    }
}

# The Order a new item of the stage takes: one more than the highest whole Order among the stage's open items, 1 when
# none of them has one. $Stage is the option as the list spells it.
function Get-NextFreeOrder($Items, $Config, [string]$Stage) {
    $orderField = @(@($Config.'item fields') | Where-Object { $null -ne $_ -and "$($_.title)" -ieq 'Order' }) | Select-Object -First 1
    $stageField = Get-StageField $Config
    if ($null -eq $orderField -or $null -eq $stageField) { return $null }
    $invariant = [Globalization.CultureInfo]::InvariantCulture
    $highest = [decimal]0
    foreach ($one in @($Items)) {
        if ([bool](Get-ItemValue $one.Document 'Done')) { continue }
        if ((Get-FieldText $one.Document $stageField) -ine $Stage) { continue }
        $number = [decimal]0
        if ([decimal]::TryParse((Get-PlainValue (Get-ItemValue $one.Document "$($orderField.title)")).Trim(), [Globalization.NumberStyles]::Float, $invariant, [ref]$number) -and $number -gt $highest) { $highest = $number }
    }
    return [long]([Math]::Floor($highest) + 1)
}

# ---- The lists' one lock (the tooling plan of 2026-12-25, unit 4): two writers take turns ----

# The lock's name: the session's namespace, and the first sixteen hex digits of the SHA-256 of the folder that holds
# the lists, its full path in lower case.
function Get-ListLockName([string]$Lists) {
    $holder = (Split-Path ([IO.Path]::GetFullPath($Lists)) -Parent).TrimEnd('\').ToLowerInvariant()
    $sha = [Security.Cryptography.SHA256]::Create()
    try { $digest = $sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($holder)) } finally { $sha.Dispose() }
    return 'Local\axkit-lists-' + (-join ($digest[0..7] | ForEach-Object { $_.ToString('x2') }))
}

# Takes the lists' lock and gives it; while another writer holds it, says so in one line and waits for it, at most
# $Seconds; $null when it was not freed in that time. A lock whose writer ended without freeing it is this one's.
function Enter-ListLock([string]$Lists, [int]$Seconds = 120) {
    $lock = New-Object System.Threading.Mutex($false, (Get-ListLockName $Lists))
    try {
        if ($lock.WaitOne(0)) { return $lock }
        Write-Host "Waiting: another writer of the lists holds their lock; this one writes when it ends (at most $Seconds seconds)."
        if ($lock.WaitOne($Seconds * 1000)) { return $lock }
    } catch [System.Threading.AbandonedMutexException] {
        return $lock
    }
    $lock.Dispose()
    return $null
}

# Frees the lock Enter-ListLock gave; nothing for $null.
function Exit-ListLock($Lock) {
    if ($null -eq $Lock) { return }
    try { $Lock.ReleaseMutex() } finally { $Lock.Dispose() }
}
