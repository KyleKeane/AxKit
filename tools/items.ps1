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
