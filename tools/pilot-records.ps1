<#
.SYNOPSIS
  The readers of records that tools\frictions.ps1 and tools\flaky.ps1 use: JSON lines and JSON files, a record's
  count, and the list of flag kinds.

.DESCRIPTION
  Dot-source it after tools\ordinal.ps1 and the other helpers. Functions only: nothing runs when it is read. The script
  stays ASCII.

  Get-Text <value>                    the value as trimmed text, '' for $null.
  Get-Value <dictionary> <name>       a dictionary's value, else $null.
  ConvertTo-Moment <text>             a date as written in a record, or $null.
  Get-Serializer                      the calling script's one JSON reader.
  Read-JsonLines <file>               the dictionaries of a file of JSON lines; a line that does not read is passed over.
  Read-JsonFile <file>                a JSON file's document, $null when it is not there or does not read.
  Get-Count <dictionary> <name>       a record's count: a whole number, else 0.
  Get-FlagKinds <scores table>        the flags' kinds, as docs\axKit\scores.json names them (flagKinds).

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\pilot-records.ps1
#>

function Get-Text($Value) { if ($null -eq $Value) { return '' } return ([string]$Value).Trim() }

function Get-Value($Dictionary, [string]$Name) {
    if ($Dictionary -is [Collections.IDictionary] -and ([Collections.IDictionary]$Dictionary).Contains($Name)) { return $Dictionary[$Name] }
    return $null
}

function ConvertTo-Moment([string]$Text) {
    if (-not $Text) { return $null }
    $parsed = [DateTimeOffset]::MinValue
    if ([DateTimeOffset]::TryParse($Text, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::AssumeLocal, [ref]$parsed)) { return $parsed }
    return $null
}

function Get-Serializer {
    if ($null -eq $script:serializer) {
        Add-Type -AssemblyName System.Web.Extensions
        $script:serializer = New-Object System.Web.Script.Serialization.JavaScriptSerializer
        $script:serializer.MaxJsonLength = [int]::MaxValue
        $script:serializer.RecursionLimit = 1000
    }
    return $script:serializer
}

function Read-JsonLines([string]$Path) {
    $found = New-Object System.Collections.Generic.List[object]
    if (-not $Path -or -not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $found }
    $reader = Get-Serializer
    foreach ($line in [IO.File]::ReadLines($Path)) {
        if (-not $line.Trim()) { continue }
        try { $document = $reader.DeserializeObject($line) } catch { continue }
        if ($document -is [Collections.IDictionary]) { $found.Add($document) }
    }
    return $found
}

function Read-JsonFile([string]$Path) {
    if (-not $Path -or -not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $null }
    $reader = Get-Serializer
    try { return $reader.DeserializeObject([IO.File]::ReadAllText($Path, [Text.Encoding]::UTF8)) } catch { return $null }
}

# A count in a record's field: a whole number, else 0.
function Get-Count($Data, [string]$Name) {
    $value = Get-Value $Data $Name
    if ($value -is [int] -or $value -is [long]) { return [int]$value }
    return 0
}

function Get-FlagKinds($ScoresData) {
    return @(@($ScoresData.flagKinds) | Where-Object { $null -ne $_ } | ForEach-Object { Get-Text $_ })
}
