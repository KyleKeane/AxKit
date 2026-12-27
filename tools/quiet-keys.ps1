<#
.SYNOPSIS
  Changes docs\axKit\quiet-keys.json by one call: adds an entry, removes one, or reconciles the file with the
  workflow graph, as QuietKeysTests reads them.

.DESCRIPTION
  The file lists the keys of the workflow graph (workflow-graph.json) that stay at their place with no sound and no
  words, each with its reason from a closed list and a note that is a sentence. QuietKeysTests holds: every quiet
  edge of the graph is listed, every entry is a quiet edge, no edge twice, every reason of the list, every note a
  sentence. This tool refuses what those tests would refuse, with their words, before they do, and changes the file as
  text: every byte outside the entries stays as it was.

    add -Node <node> -Action <key> -Why <reason> -Note <sentence>
        one entry at the end. The edge must be a quiet edge of the graph and not yet listed. With -LikeOthers the
        reason and the note are those of the same key at another app's same place (the node after its app's name).
    remove -Node <node> -Action <key>
        the entry is taken out.
    reconcile [-LikeOthers]
        every entry that is no longer a quiet edge of the graph is taken out (the map was written again); every quiet
        edge the file lacks is named, for a person to give its reason, or given the reason and note of the same key at
        another app's same place with -LikeOthers. It never invents a reason. Exit 1 while an edge is still named.

  The reasons: screen reader says it; acts elsewhere; left alone; no command here; mended, the map is older.
  -Repository is the repository's folder, in place of this one (the tests, on copies). One line is printed for each
  thing written. The script stays ASCII.

.EXAMPLE
  .\tools\quiet-keys.ps1 reconcile
  .\tools\quiet-keys.ps1 reconcile -LikeOthers
  .\tools\quiet-keys.ps1 add -Node "axTask.list|none" -Action ctrl+pagedown -Why "screen reader says it" -Note "The selection goes to the last row and the screen reader reads it."
  .\tools\quiet-keys.ps1 remove -Node "axTask.list|none" -Action ctrl+pagedown

.ROLE
  Group: write
  For: builder, coordinator, writer
  Example: .\tools\quiet-keys.ps1 reconcile -LikeOthers
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)][ValidateSet('add', 'remove', 'reconcile')][string]$Command,
    [string]$Node = '',
    [string]$Action = '',
    [string]$Why = '',
    [string]$Note = '',
    [switch]$LikeOthers,
    [string]$Repository = ''
)

$ErrorActionPreference = 'Stop'
$base = $Repository
if (-not $base) { $base = Split-Path -Parent $PSScriptRoot }
. (Join-Path $PSScriptRoot 'tracking-lines.ps1')

$reasons = @('screen reader says it', 'acts elsewhere', 'left alone', 'no command here', 'mended, the map is older')
$keysPath = Join-Path $base 'docs\axKit\quiet-keys.json'
$graphPath = Join-Path $base 'docs\axKit\workflow-graph.json'

function Stop-With([string]$Words) {
    Write-Host "quiet-keys: $Words"
    exit 1
}

# The edges that stay at their place with no kind of event and no words, as QuietKeysTests finds them.
function Get-QuietEdges {
    $graph = [IO.File]::ReadAllText($graphPath) | ConvertFrom-Json
    $found = New-Object System.Collections.Generic.List[string]
    foreach ($place in @($graph.nodes)) {
        foreach ($edge in @($place.edges)) {
            if ($edge.to -ceq $place.id -and "$($edge.kind)".Length -eq 0 -and "$($edge.said)".Length -eq 0) {
                $found.Add("$($place.id), $($edge.action)")
            }
        }
    }
    return $found.ToArray()
}

function Get-Listed($Entries) {
    $listed = @()
    foreach ($line in $Entries) {
        $one = @($line | ConvertFrom-Json)[0]
        $listed += [pscustomobject]@{ Node = "$($one.node)"; Action = "$($one.action)"; Why = "$($one.why)"; Note = "$($one.note)"; Line = $line }
    }
    return $listed
}

function Get-NoteRefusal([string]$Text) {
    if ($Text.Length -lt 20 -or $Text -notmatch '^[\p{L}]' -or -not $Text.EndsWith('.') -or -not $Text.Contains(' ')) {
        return 'the note is not a sentence (at least 20 characters, starting with a letter, with a space, ending with a full stop)'
    }
    return ''
}

function New-EntryLine([string]$EntryNode, [string]$EntryAction, [string]$EntryWhy, [string]$EntryNote) {
    return '    {"node": ' + (ConvertTo-JsonText $EntryNode) + ', "action": ' + (ConvertTo-JsonText $EntryAction) + ', "why": ' + (ConvertTo-JsonText $EntryWhy) + ', "note": ' + (ConvertTo-JsonText $EntryNote) + '}'
}

# The place of a node is what follows its app's name: "axTask.list|none" is at "list|none".
function Get-Place([string]$Id) {
    $at = $Id.IndexOf('.')
    if ($at -lt 0) { return $Id }
    return $Id.Substring($at + 1)
}

function Find-Like($Listed, [string]$LikeNode, [string]$LikeAction) {
    $place = Get-Place $LikeNode
    foreach ($one in $Listed) {
        if ($one.Action -ceq $LikeAction -and (Get-Place $one.Node) -ceq $place -and $one.Node -cne $LikeNode) { return $one }
    }
    return $null
}

$file = Read-TrackingFile $keysPath '^\s*"keys":\s*\[\s*$'
if ($null -eq $file) { Stop-With 'docs/axKit/quiet-keys.json has no "keys" list.' }
$entries = @(Get-TrackingEntries $file)
$listed = @(Get-Listed $entries)
$quiet = @(Get-QuietEdges)

if ($Command -eq 'add') {
    if (-not $Node -or -not $Action) { Stop-With 'add needs -Node and -Action.' }
    $edge = "$Node, $Action"
    if ($listed | Where-Object { "$($_.Node), $($_.Action)" -ceq $edge }) { Stop-With "Listed twice in quiet-keys.json: $edge" }
    if ($quiet -cnotcontains $edge) { Stop-With "An entry of docs/axKit/quiet-keys.json is no quiet edge of workflow-graph.json: $edge" }
    $reason = $Why
    $sentence = $Note
    if ($LikeOthers) {
        $like = Find-Like $listed $Node $Action
        if ($null -eq $like) { Stop-With "No other app lists the key $Action at the place $(Get-Place $Node): give -Why and -Note." }
        $reason = $like.Why
        $sentence = $like.Note
    }
    if ($reasons -cnotcontains $reason) { Stop-With "$edge`: the reason ""$reason"" is not of the list ($($reasons -join '; '))" }
    $refusal = Get-NoteRefusal $sentence
    if ($refusal) { Stop-With "$edge`: $refusal" }
    Save-TrackingFile $file ($entries + (New-EntryLine $Node $Action $reason $sentence))
    Write-Host "quiet-keys: added $edge, $reason ($($entries.Count + 1) entries)."
    exit 0
}

if ($Command -eq 'remove') {
    if (-not $Node -or -not $Action) { Stop-With 'remove needs -Node and -Action.' }
    $edge = "$Node, $Action"
    $kept = @($listed | Where-Object { "$($_.Node), $($_.Action)" -cne $edge })
    if ($kept.Count -eq $listed.Count) { Stop-With "Not listed in quiet-keys.json: $edge" }
    Save-TrackingFile $file @($kept | ForEach-Object { $_.Line })
    Write-Host "quiet-keys: removed $edge ($($kept.Count) entries)."
    if ($quiet -ccontains $edge) { Write-Host "quiet-keys: the edge is still quiet in the map, so QuietKeysTests will name it missing." }
    exit 0
}

# reconcile
$removed = 0
$added = 0
$keep = @()
foreach ($one in $listed) {
    if ($quiet -ccontains "$($one.Node), $($one.Action)") { $keep += $one } else {
        $removed++
        Write-Host "quiet-keys: removed $($one.Node), $($one.Action): no longer a quiet edge of the map."
    }
}
$lines = @($keep | ForEach-Object { $_.Line })
$open = 0
foreach ($edge in $quiet) {
    if ($keep | Where-Object { "$($_.Node), $($_.Action)" -ceq $edge }) { continue }
    $at = $edge.IndexOf(', ')
    $edgeNode = $edge.Substring(0, $at)
    $edgeAction = $edge.Substring($at + 2)
    $like = $null
    if ($LikeOthers) { $like = Find-Like $keep $edgeNode $edgeAction }
    if ($null -ne $like) {
        $lines += New-EntryLine $edgeNode $edgeAction $like.Why $like.Note
        $added++
        Write-Host "quiet-keys: added $edge, the reason and note of $($like.Node)."
    } else {
        $open++
        Write-Host "quiet-keys: MISSING $edge : give its reason (quiet-keys.ps1 add -Node ""$edgeNode"" -Action $edgeAction -Why <reason> -Note <sentence>)."
    }
}
if ($removed -gt 0 -or $added -gt 0) { Save-TrackingFile $file $lines }
Write-Host "quiet-keys: $removed removed, $added added, $open still to give a reason ($($lines.Count) entries)."
if ($open -gt 0) { exit 1 }
exit 0
