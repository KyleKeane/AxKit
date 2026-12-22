<#
.SYNOPSIS
  The one reading and writing of a tracking file that holds a list one entry a line (docs\axKit\owed.json,
  docs\axKit\quiet-keys.json), for the scripts that change them: tools\owed.ps1 and tools\quiet-keys.ps1.

.DESCRIPTION
  Dot-source it. A tracking file is edited as text, never parsed and written again, so that every byte outside the
  entries that change stays as it was: the byte order mark (or none), the line ends, the order, the spacing.

  Read-TrackingFile <path> <open pattern> gives the file: its Path, its Bom (true when it starts with one), its Newline
  (CRLF or LF, the file's own), its Lines and the places Open and Close of the list, the line that matches the pattern
  (for example '^\s*"owed":\s*\[\s*$') and the first line after it that is only a closing bracket. $null when the
  file has no such list.

  Get-TrackingEntries <file> gives the lines between Open and Close without their trailing commas. Save-TrackingFile
  <file> <entries> writes the file again with those entries between the two lines, a comma after each but the last,
  and returns after the write.

  ConvertTo-JsonText <text> gives a text as a JSON string with its quotes: backslash and quote escaped, and a text
  with a line end or another control character refused (a tracking entry is one line).

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\tracking-lines.ps1
#>

function Read-TrackingFile([string]$Path, [string]$OpenPattern) {
    $bytes = [IO.File]::ReadAllBytes($Path)
    $bom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $skip = 0
    if ($bom) { $skip = 3 }
    $text = (New-Object System.Text.UTF8Encoding($false)).GetString($bytes, $skip, $bytes.Length - $skip)
    $newline = "`n"
    if ($text.Contains("`r`n")) { $newline = "`r`n" }
    $lines = $text.Split([string[]]@($newline), [StringSplitOptions]::None)
    $open = -1
    $close = -1
    for ($i = 0; $i -lt $lines.Length; $i++) {
        if ($open -lt 0) {
            if ($lines[$i] -match $OpenPattern) { $open = $i }
        } elseif ($lines[$i] -match '^\s*\]\s*,?\s*$') {
            $close = $i
            break
        }
    }
    if ($open -lt 0 -or $close -lt 0) { return $null }
    return [pscustomobject]@{ Path = $Path; Bom = $bom; Newline = $newline; Lines = $lines; Open = $open; Close = $close }
}

function Get-TrackingEntries($File) {
    $entries = @()
    for ($i = $File.Open + 1; $i -lt $File.Close; $i++) {
        $entries += ($File.Lines[$i] -replace ',\s*$', '')
    }
    return $entries
}

function Save-TrackingFile($File, [string[]]$Entries) {
    $out = New-Object System.Collections.Generic.List[string]
    for ($i = 0; $i -le $File.Open; $i++) { $out.Add($File.Lines[$i]) }
    for ($i = 0; $i -lt $Entries.Length; $i++) {
        $comma = ','
        if ($i -eq $Entries.Length - 1) { $comma = '' }
        $out.Add($Entries[$i] + $comma)
    }
    for ($i = $File.Close; $i -lt $File.Lines.Length; $i++) { $out.Add($File.Lines[$i]) }
    $body = (New-Object System.Text.UTF8Encoding($false)).GetBytes(($out -join $File.Newline))
    $all = $body
    if ($File.Bom) { $all = [byte[]]@(0xEF, 0xBB, 0xBF) + $body }
    [IO.File]::WriteAllBytes($File.Path, $all)
}

# The file written again from all its lines (a change in the middle of a file, tools\families-write.ps1), with its own
# byte order mark and line ends.
function Save-TrackingLines($File, [string[]]$AllLines) {
    $body = (New-Object System.Text.UTF8Encoding($false)).GetBytes(($AllLines -join $File.Newline))
    $all = $body
    if ($File.Bom) { $all = [byte[]]@(0xEF, 0xBB, 0xBF) + $body }
    [IO.File]::WriteAllBytes($File.Path, $all)
}

function ConvertTo-JsonText([string]$Text) {
    if ($Text -match '[\x00-\x1F]') { throw 'a tracking entry is one line: no line end or control character in its words' }
    return '"' + ($Text.Replace('\', '\\').Replace('"', '\"')) + '"'
}
