<#
.SYNOPSIS
  axKit's hand-back hook: Claude Code runs it when a builder or a writer is about to stop (a SubagentStop hook,
  matcher builder|writer, .claude/settings.json; its entry is kept as data in tools/hooks/claude-guard-settings.json),
  and while the agent's worktree has no hand-back record that is ok, it keeps the agent working and tells it the one
  command to run.

.DESCRIPTION
  Why it exists (the tooling plan of 2026-12-25, section 2, the moment "hand-back"): a builder stopped with its checks
  not run, and nothing held it until the bring. tools\hand-back.ps1 writes the record; tools\bring.ps1 refuses a
  worktree whose record is not ok (the second lock); this hook is the first: the builder cannot stop before its record
  says ok. It runs no check itself: it asks Test-HandBack (tools\hand-back-record.ps1) whether the record is there, ok
  and still the worktree's state, which takes a few git calls.

  Claude Code gives the stop as JSON on standard input (code.claude.com/docs/en/hooks, SubagentStop): the common
  fields (session_id, transcript_path, cwd, permission_mode, hook_event_name) and stop_hook_active, agent_id,
  agent_type, agent_transcript_path, last_assistant_message. Read here: cwd, agent_id, agent_type and
  agent_transcript_path; each may be missing, and a missing one never keeps an agent from stopping.
    - The worktree: the git worktree that holds cwd; when cwd is the main checkout or no worktree (the page does not
      say whose folder a subagent's cwd is), {repo}\.claude\worktrees\agent-<agent_id>, where Claude Code makes them.
    - The record ok: exit 0 with nothing written; the agent stops. Its count of refusals is removed.
    - Not ok: exit 0 with {"decision": "block", "reason": ...} on the output, which keeps the agent working and gives
      it the reason: why the record is not ok, and the hand-back command (the unit and the report from the record
      when there is one, else from the hand-back line of the agent's prompt in its transcript, else in words).
    - The third stop of one agent while not ok: it stops. Two refusals are counted in
      %TEMP%\axkit-work\hand-back\refusals\<agent_id>.json; then the hook lets the agent stop, says so to the user
      (systemMessage), and writes "letGo" into the count: the record stays refused, and the bring refuses the work.
    - Anything it cannot do (no JSON on the input, no worktree found, a git call that fails, its own error): the agent
      stops, and the hook says so to the user (systemMessage). A hook that keeps an agent from stopping on its own
      fault would keep it from ever ending; the bring is still there.
  It always ends with exit code 0: exit code 2 would keep the agent working with the error output as its reason, and
  the page says onFailure has no effect on SubagentStop. Its output is one JSON object or nothing, ASCII.

  -Folder is the hand-back folder in place of %TEMP%\axkit-work\hand-back (the records and the counts; for tries on
  stand-in records). Windows PowerShell 5.1, ASCII.

.EXAMPLE
  '{"hook_event_name":"SubagentStop","cwd":"C:\\work\\axkit\\.claude\\worktrees\\agent-a1","agent_id":"a1","agent_type":"builder"}' | powershell -NoProfile -File tools\hooks\claude-hand-back.ps1

.ROLE
  Group: helper
  For: scripts
  Example: '{"cwd":"C:\\work\\axkit\\.claude\\worktrees\\agent-a1","agent_id":"a1","agent_type":"builder"}' | powershell -NoProfile -File tools\hooks\claude-hand-back.ps1
#>
param(
    [string]$Folder = ''
)

# A line git writes as an error must not end the script: every answer is read and judged instead.
$ErrorActionPreference = 'Continue'
$refusalsAllowed = 2

# The answer: one JSON object on the output, every character past ASCII written as \uXXXX, then exit code 0.
function Exit-Answer($answer) {
    if ($null -ne $answer) {
        $text = ConvertTo-Json -InputObject $answer -Compress
        $ascii = New-Object Text.StringBuilder
        foreach ($c in $text.ToCharArray()) {
            if ([int]$c -lt 128) { [void]$ascii.Append($c) } else { [void]$ascii.Append(('\u{0:x4}' -f [int]$c)) }
        }
        [Console]::Out.Write($ascii.ToString())
    }
    exit 0
}

# The agent stops, and the user is told why it was not judged.
function Exit-Unchecked([string]$why) {
    Exit-Answer ([ordered]@{ systemMessage = "axKit's hand-back hook: $why; the agent stops unchecked, and tools\bring.ps1 still reads its hand-back record." })
}

# The root of the git worktree that holds the folder, '' when the folder is the main checkout, no repository or not there.
function Find-Worktree([string]$start) {
    if (-not $start -or -not (Test-Path -LiteralPath $start -PathType Container)) { return '' }
    $lines = @(& git -C $start rev-parse --path-format=absolute --show-toplevel --git-dir --git-common-dir 2>$null | ForEach-Object { ([string]$_).Trim() })
    if ($LASTEXITCODE -ne 0 -or $lines.Count -lt 3) { return '' }
    if ($lines[1].Replace('\', '/').TrimEnd('/') -ieq $lines[2].Replace('\', '/').TrimEnd('/')) { return '' }
    return $lines[0].Replace('/', '\')
}

# The hand-back command for the reason: from the record, else from the agent's prompt in its transcript, else in words.
function Get-HandBackLine($record, [string]$transcript) {
    if ($null -ne $record -and "$($record.unit)".Trim() -and "$($record.report)".Trim()) {
        return ".\tools\hand-back.ps1 -Unit $($record.unit) -Report $($record.report)"
    }
    try {
        if ($transcript.StartsWith('~')) { $transcript = $env:USERPROFILE + $transcript.Substring(1) }
        if ($transcript -and (Test-Path -LiteralPath $transcript -PathType Leaf)) {
            # The prompt is at the transcript's start: its first two megabytes are read, never the whole of a long run.
            $stream = [IO.File]::Open($transcript, 'Open', 'Read', 'ReadWrite')
            try {
                $buffer = New-Object byte[] ([Math]::Min($stream.Length, 2MB))
                $read = $stream.Read($buffer, 0, $buffer.Length)
            } finally { $stream.Dispose() }
            $text = (New-Object Text.UTF8Encoding($false)).GetString($buffer, 0, $read)
            # Written as JSON there: a backslash is doubled.
            $found = [regex]::Match($text, 'hand-back\.ps1 -Unit (\S+) -Report (\S+)')
            if ($found.Success) {
                $unit = $found.Groups[1].Value.Replace('\\', '\')
                $report = ($found.Groups[2].Value -replace '(\\n|\\r|"|;|,|\.)+$', '').Replace('\\', '\')
                return ".\tools\hand-back.ps1 -Unit $unit -Report $report"
            }
        }
    } catch { }
    return '.\tools\hand-back.ps1 -Unit <the unit file your prompt names> -Report <the report file your prompt names>'
}

try {
    $reader = New-Object IO.StreamReader([Console]::OpenStandardInput(), (New-Object Text.UTF8Encoding($false)))
    $stop = $null
    try { $stop = $reader.ReadToEnd() | ConvertFrom-Json -ErrorAction Stop } catch { $stop = $null }
    if ($null -eq $stop -or $stop -is [array]) { Exit-Unchecked 'the stop it was given does not read as JSON' }

    $cwd = "$($stop.cwd)".Trim()
    $agentId = "$($stop.agent_id)".Trim()
    $agentType = "$($stop.agent_type)".Trim()
    $who = (@($agentType, $agentId) | Where-Object { $_ }) -join ' '
    if (-not $who) { $who = 'with no id' }

    $tools = Split-Path -Parent $PSScriptRoot
    $repo = Split-Path -Parent $tools
    . (Join-Path $tools 'ordinal.ps1')
    . (Join-Path $tools 'hand-back-record.ps1')

    $worktree = Find-Worktree $cwd
    if (-not $worktree -and $agentId) {
        $leaf = if ($agentId.StartsWith('agent-')) { $agentId } else { 'agent-' + $agentId }
        $worktree = Find-Worktree (Join-Path $repo (Join-Path '.claude\worktrees' $leaf))
    }
    if (-not $worktree) { Exit-Unchecked "no worktree was found for the agent $who (cwd '$cwd')" }

    $result = Test-HandBack $worktree $Folder
    $countFolder = Join-Path (Get-HandBackFolder $Folder) 'refusals'
    $countName = if ($agentId) { $agentId } else { Split-Path -Leaf $worktree }
    $countPath = Join-Path $countFolder (($countName -replace '[^A-Za-z0-9._-]', '_') + '.json')

    if ($result.Ok) {
        if (Test-Path -LiteralPath $countPath) { Remove-Item -LiteralPath $countPath -ErrorAction SilentlyContinue }
        Exit-Answer $null
    }

    $refusals = 0
    if (Test-Path -LiteralPath $countPath -PathType Leaf) {
        try { $refusals = [int](([IO.File]::ReadAllText($countPath) | ConvertFrom-Json -ErrorAction Stop).refusals) } catch { $refusals = 0 }
    }
    $letGo = $refusals -ge $refusalsAllowed
    if (-not $letGo) { $refusals++ }
    $count = [ordered]@{ agent = $countName; type = $agentType; worktree = $worktree; refusals = $refusals; letGo = $letGo; why = $result.Why; at = (Get-Date).ToString('yyyy-MM-ddTHH:mm:ss') }
    [void][IO.Directory]::CreateDirectory($countFolder)
    [IO.File]::WriteAllText($countPath, (ConvertTo-Json -InputObject $count) + "`n", (New-Object Text.UTF8Encoding($false)))

    if ($letGo) {
        Exit-Answer ([ordered]@{ systemMessage = "axKit's hand-back hook: the agent $who stops after $refusalsAllowed refusals, its hand-back still not ok ($($result.Why)); tools\bring.ps1 refuses the worktree $worktree until its record is ok." })
    }

    $line = Get-HandBackLine $result.Record "$($stop.agent_transcript_path)"
    $reason = "axKit's hand-back hook: you may not stop yet: $($result.Why). Run the hand-back from your worktree's root, the script alone in the command, as one background task, and wait for its end before you stop (a stop while it runs is counted as a refusal): $line ; mend what it refuses, run it again, and stop when its last line says hand-back: ok. (Refusal $refusals of ${refusalsAllowed}: after the last one you may stop, and the bring refuses the work.)"
    Exit-Answer ([ordered]@{ decision = 'block'; reason = $reason })
} catch {
    Exit-Unchecked "its own error: $($_.Exception.Message)"
}
