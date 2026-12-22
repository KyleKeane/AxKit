<#
.SYNOPSIS
Prints what a session of Claude Code used, in tokens, by model and by agent (the main conversation and each
subagent), from the usage fields of its transcript files.

.DESCRIPTION
The maintainer's wish of 2026-12-20: to know what a session cost, by model and by agent, and a regular clear point.
This is the tally; it prices nothing and judges nothing.

With no -Transcript the session is the newest transcript of this project's folder under the profile's
.claude\projects (the folder is named from the repository's path, each character that is no letter or digit a
hyphen; for a worktree of the repository, the folder of the main checkout is looked for when its own has none).
-Transcript <file> is one session's transcript file; -Transcript <folder> is a folder of transcripts, of which the
newest is the session. A session's subagents are the transcripts of the folder named like the file beside it, under
subagents.

-Since <time> counts only the calls made at or after the time (any form a date and time are written in; with no zone
the computer's own).

The page is a line for each agent and model: calls, tokens in (fresh input), tokens out, cache written, cache read;
then the same by model, and the sum. A call is one answer of the model, counted once however many times the
transcript repeats its record. Only numbers, model names and the agents' file names are printed, never a line of
a transcript's text; every printed line goes through tools\redact.ps1. A file that holds no usage line is no
transcript, and is refused (exit 1). The script stays ASCII.

.EXAMPLE
  .\tools\usage.ps1
  .\tools\usage.ps1 -Since '2026-12-21 08:00'
  .\tools\usage.ps1 -Transcript $folder

.ROLE
  Group: measure
  For: coordinator
  Example: .\tools\usage.ps1 -Since '2026-12-21 08:00'
#>
[CmdletBinding()]
param([string]$Since = '', [string]$Transcript = '')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')
$redact = Join-Path $PSScriptRoot 'redact.ps1'
$out = New-Object System.Collections.Generic.List[string]

function Stop-Usage([int]$Code) {
    $out | & $redact
    exit $Code
}

# The transcript folder of a path: the profile's .claude\projects, then the path with each character that is no letter or digit a hyphen.
function Get-ProjectFolder([string]$Path) {
    $named = [regex]::Replace($Path, '[^A-Za-z0-9]', '-')
    return Join-Path (Join-Path (Join-Path $env:USERPROFILE '.claude') 'projects') $named
}

$cut = ''
if ($Since) {
    $parsed = [datetime]::MinValue
    $styles = [Globalization.DateTimeStyles]::AssumeLocal -bor [Globalization.DateTimeStyles]::AdjustToUniversal
    if (-not [datetime]::TryParse($Since, [Globalization.CultureInfo]::InvariantCulture, $styles, [ref]$parsed)) {
        $out.Add("usage: -Since '$Since' is no date and time.")
        Stop-Usage 1
    }
    $cut = $parsed.ToString('yyyy-MM-ddTHH:mm:ss.fff', [Globalization.CultureInfo]::InvariantCulture)
}

# The session: its main transcript file.
$main = $null
if ($Transcript) {
    if (Test-Path -LiteralPath $Transcript -PathType Leaf) { $main = Get-Item -LiteralPath $Transcript }
    elseif (Test-Path -LiteralPath $Transcript -PathType Container) {
        $main = Get-ChildItem -LiteralPath $Transcript -Filter '*.jsonl' -File | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    }
    else {
        $out.Add('usage: -Transcript names no file and no folder.')
        Stop-Usage 1
    }
}
else {
    $folder = Get-ProjectFolder $root
    $marker = $root.IndexOf('\.claude\worktrees\', [StringComparison]::OrdinalIgnoreCase)
    if (-not (Test-Path -LiteralPath $folder) -and $marker -gt 0) { $folder = Get-ProjectFolder $root.Substring(0, $marker) }
    if (Test-Path -LiteralPath $folder -PathType Container) {
        $main = Get-ChildItem -LiteralPath $folder -Filter '*.jsonl' -File | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    }
}
if (-not $main) {
    $out.Add('usage: no transcript found; name one with -Transcript.')
    Stop-Usage 1
}

$files = @([pscustomobject]@{ Agent = 'main'; Path = $main.FullName })
$agents = Join-Path (Join-Path $main.DirectoryName ([IO.Path]::GetFileNameWithoutExtension($main.Name))) 'subagents'
if (Test-Path -LiteralPath $agents -PathType Container) {
    foreach ($one in @(Get-ChildItem -LiteralPath $agents -Filter '*.jsonl' -File)) {
        $files += [pscustomobject]@{ Agent = [IO.Path]::GetFileNameWithoutExtension($one.Name); Path = $one.FullName }
    }
}

$idPattern = [regex]'"id":"(msg_[A-Za-z0-9]+)"'
$modelPattern = [regex]'"model":"(claude-[a-z0-9.-]+)"'
$stampPattern = [regex]'"timestamp":"([0-9T:.-]+)Z?"'
$usagePattern = [regex]'"usage":\{'
$fields = 'input_tokens', 'output_tokens', 'cache_creation_input_tokens', 'cache_read_input_tokens'
$fieldPatterns = @{}
foreach ($f in $fields) { $fieldPatterns[$f] = [regex]('"' + $f + '":(\d+)') }

$rows = New-Object System.Collections.Generic.List[object]
$seen = 0
$conversationSize = [long]-1
foreach ($file in $files) {
    $messages = @{}
    foreach ($line in [IO.File]::ReadLines($file.Path)) {
        if ($line.IndexOf('"type":"assistant"') -lt 0) { continue }
        $usages = $usagePattern.Matches($line)
        if ($usages.Count -eq 0) { continue }
        $id = $idPattern.Match($line)
        if (-not $id.Success) { continue }
        $seen++
        if ($file.Agent -eq 'main') {
            # The size of the conversation: what the newest answer of the main conversation read in (fresh input, cache written, cache read).
            $lastTail = $line.Substring($usages[$usages.Count - 1].Index)
            $size = [long]0
            foreach ($f in 'input_tokens', 'cache_creation_input_tokens', 'cache_read_input_tokens') {
                $found = $fieldPatterns[$f].Match($lastTail)
                if ($found.Success) { $size += [long]$found.Groups[1].Value }
            }
            $conversationSize = $size
        }
        if ($cut) {
            $stamp = $stampPattern.Match($line)
            if ($stamp.Success -and [string]::CompareOrdinal($stamp.Groups[1].Value, $cut) -lt 0) { continue }
        }
        $tail = $line.Substring($usages[$usages.Count - 1].Index)
        $model = $modelPattern.Match($line)
        $entry = @{ model = $(if ($model.Success) { $model.Groups[1].Value } else { 'unknown' }) }
        foreach ($f in $fields) {
            $found = $fieldPatterns[$f].Match($tail)
            $entry[$f] = $(if ($found.Success) { [long]$found.Groups[1].Value } else { [long]0 })
        }
        $messages[$id.Groups[1].Value] = $entry
    }
    foreach ($group in @($messages.Values | Group-Object { $_.model })) {
        $row = [ordered]@{ Agent = $file.Agent; Model = $group.Name; Calls = [long]$group.Count }
        foreach ($f in $fields) { $row[$f] = [long]($group.Group | ForEach-Object { $_[$f] } | Measure-Object -Sum).Sum }
        $rows.Add([pscustomobject]$row)
    }
}

if ($seen -eq 0) {
    $out.Add('usage: the file holds no usage line of a model''s answer; it is no transcript of Claude Code.')
    Stop-Usage 1
}

function Format-Row([string]$Name, [string]$Model, $Calls, $Fresh, $Answered, $Written, $Cached) {
    return ('{0,-26} {1,-24} {2,6} {3,12} {4,12} {5,14} {6,14}' -f $Name, $Model, $Calls, $Fresh, $Answered, $Written, $Cached)
}
function Add-Sum($Items) {
    $sum = [ordered]@{ Calls = [long]0; Input = [long]0; Output = [long]0; Written = [long]0; Read = [long]0 }
    foreach ($item in $Items) {
        $sum.Calls += $item.Calls
        $sum.Input += $item.input_tokens
        $sum.Output += $item.output_tokens
        $sum.Written += $item.cache_creation_input_tokens
        $sum.Read += $item.cache_read_input_tokens
    }
    return $sum
}

$out.Add('Tokens used, by agent and model. Columns: agent, model, calls, in (fresh), out, cache written, cache read.')
if ($cut) { $out.Add("Counted from $Since on.") }
$out.Add((Format-Row 'agent' 'model' 'calls' 'in' 'out' 'cache written' 'cache read'))
foreach ($row in @(Sort-Ordinal @($rows | ForEach-Object { $_ }) { "{0}`t{1}`t{2}" -f $(if ($_.Agent -eq 'main') { '0' } else { '1' }), $_.Agent, $_.Model })) {
    $out.Add((Format-Row $row.Agent $row.Model $row.Calls $row.input_tokens $row.output_tokens $row.cache_creation_input_tokens $row.cache_read_input_tokens))
}
$out.Add('')
$out.Add('By model.')
foreach ($group in @(Sort-Ordinal @($rows | Group-Object Model) { $_.Name })) {
    $sum = Add-Sum $group.Group
    $out.Add((Format-Row 'all-agents' $group.Name $sum.Calls $sum.Input $sum.Output $sum.Written $sum.Read))
}
$out.Add('')
$all = Add-Sum $rows
$out.Add((Format-Row 'sum' 'all-models' $all.Calls $all.Input $all.Output $all.Written $all.Read))
$out.Add('')
$out.Add('The clear point (docs/axKit/process.json, "clear-point"): what this page can read of its conditions, and no verdict.')
if ($conversationSize -ge 0) { $out.Add("  The conversation's size: the newest answer of the main conversation read $conversationSize tokens in.") }
else { $out.Add("  The conversation's size: not read (no answer of the main conversation in the transcript).") }
$newest = $null
foreach ($one in @($files | Where-Object { $_.Agent -ne 'main' })) {
    $written = (Get-Item -LiteralPath $one.Path).LastWriteTime
    if ($null -eq $newest -or $written -gt $newest) { $newest = $written }
}
if ($null -eq $newest) { $out.Add('  Builders and other agents: the session has no agent transcript.') }
else { $out.Add("  Builders and other agents: the newest agent transcript was written $([long][Math]::Round(((Get-Date) - $newest).TotalMinutes)) minute(s) ago; a recent write may mean one still runs.") }
$out.Add('  Not readable here: that everything is on main and pushed and the build read, that what he heard is on its items, that the working notes say what comes next, and that no question to him is open.')
Stop-Usage 0
