<#
.SYNOPSIS
  Dot-sourced by the tools that run long: writes one line of times when a run ends (what ran, when it started, how many
  seconds it took, whether it passed), for tools\times.ps1 to print and for tools\health.ps1 to read the push's seconds.

.DESCRIPTION
  Dot-source it after tools\siblings.ps1 and tools\work-folders.ps1: . (Join-Path $root 'tools\time-log.ps1')

  Write-TimeLine <kind> <what> <started> <passed> [-Waited <seconds>] [-File <path>] [-Holder <name>] [-InFlight <n>]
  appends one JSON line to
  times.jsonl in the notes folder of the management repository beside this one (<parent>\axkit-management\.process,
  Get-NotesFolder; never this repository). The line, keys in a fixed order:
    {"kind":"test","what":"axKit; class GuardTests","started":"2026-12-21T10:00:00+01:00","seconds":123,"waited":4,"holder":"agent-one","inFlight":1,"passed":true}
  holder is the folder of the worktree or checkout the run came from, its last part alone (letters, digits, dots,
  dashes and underscores; never a path), and inFlight is how many test slots and window locks were held, its own
  aside, at the moment the run took its lock (Get-LocksInFlight of tools\test-slot.ps1). Each is left out when not
  given, and a line without them still reads everywhere. Since 2026-12-29 only tools\window-passes.ps1 -Run passes
  -InFlight, and nothing reads the key (the queue page of tools\times.ps1 left with the queue trial); the parameter
  stays while that script passes it. The commit step and the push check, being protected files, would pass -Holder
  (Split-Path -Leaf $root) to their Write-TimeLine call.
  kind is one of: test (test.ps1), window (window-passes.ps1 -Run), commit (the commit step), push (the push check),
  builder (bring.ps1: a builder's worktree from its making to its bring).
  what holds names of projects, classes and apps and nothing else: any other character is dropped, so that no path and
  no output can get into a line. seconds and waited are whole seconds; waited is the time spent at the locks before the
  run began (0 when none).

  It never fails and never prints: where the management repository is not beside this one, or the file cannot be
  written, the line is not kept and the run goes on. The commit step and the push check are protected files; they
  call Write-TimeLine around their own work (the lines each would need are in the report that built this).

  The script stays ASCII.

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\time-log.ps1
#>

function Get-TimesFile { return (Join-Path (Get-NotesFolder) 'times.jsonl') }

# Only letters, digits and the few marks of a name list; a path or an output line cannot pass.
function ConvertTo-PlainWhat([string]$Text) {
    return (($Text -replace '[^A-Za-z0-9 ,;._+-]', '') -replace '\.\.+', '.').Trim()
}

# A holder is a folder's last part: letters, digits, dots, dashes and underscores alone, never a path.
function ConvertTo-PlainHolder([string]$Text) {
    $last = @($Text -split '[\\/]' | Where-Object { $_.Trim() }) | Select-Object -Last 1
    if ($null -eq $last) { return '' }
    return ("$last" -replace '[^A-Za-z0-9._-]', '')
}

function Write-TimeLine([string]$Kind, [string]$What, [datetime]$Started, [bool]$Passed, [double]$Waited = 0, [string]$File = '', [string]$Holder = '', [int]$InFlight = -1) {
    try {
        if (-not $File) {
            $beside = Get-BesideFolder 'axkit-management'
            if (-not (Test-Path -LiteralPath $beside)) { return }
            $File = Get-TimesFile
        }
        $seconds = [long][Math]::Round(((Get-Date) - $Started).TotalSeconds)
        if ($seconds -lt 0) { $seconds = 0 }
        $line = '{"kind":"' + (ConvertTo-PlainWhat $Kind) + '","what":"' + (ConvertTo-PlainWhat $What) + '","started":"' +
            $Started.ToString('yyyy-MM-ddTHH:mm:sszzz', [Globalization.CultureInfo]::InvariantCulture) + '","seconds":' + $seconds +
            ',"waited":' + [long][Math]::Round($Waited) +
            $(if ((ConvertTo-PlainHolder $Holder)) { ',"holder":"' + (ConvertTo-PlainHolder $Holder) + '"' } else { '' }) +
            $(if ($InFlight -ge 0) { ',"inFlight":' + $InFlight } else { '' }) +
            ',"passed":' + $(if ($Passed) { 'true' } else { 'false' }) + '}'
        [IO.Directory]::CreateDirectory((Split-Path -Parent $File)) | Out-Null
        [IO.File]::AppendAllText($File, $line + "`n", (New-Object System.Text.UTF8Encoding $false))
    } catch { }
}
