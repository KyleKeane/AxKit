<#
.SYNOPSIS
  The start of a working session, in one run: is main behind origin/main, where do the repositories beside this one
  stand, do the reports on GitHub and the priorities list agree, did an outside program change. A few lines, each
  starting with what was checked and ending with "ok" or with what to do.

.DESCRIPTION
  The checks, in the order their lines are printed, each by the script that owns it where one does; none of those
  scripts is changed or copied here:

    - code: git fetch origin, then how many commits main lacks of origin/main (and the branch in hand, when it is
      another).
    - worktrees: in one line, the worktrees whose branch holds commits main lacks: how many, how many of them the record
      of brings says tools\bring.ps1 brought (they may be removed: the maintainer's step, by a named list), how many
      were made before that record began, and by name only those made since and not brought, the only ones that make
      the line ask (tools\bring-record.ps1 reads the record; every name is in %TEMP%\axkit-work\worktrees.txt).
    - build: how GitHub's build of origin/main's newest commit ended (gh), since a push that git took can still fail
      there.
    - main's protection on GitHub: no force push, no deletion, admins included (asked with gh api, read only).
    - guard: whether Claude Code's settings run tools\hooks\claude-guard.ps1 (the hard blocks,
      docs/axKit/working-process.md section 3), and whether its table reads.
    - computer: tools\new-computer.ps1 -Check: the programs, the sign-in of gh, git's identity and hooks, the
      repositories beside this one, NVDA's add-on, the folders of the work.
    - The one-line checks of the priorities list, rows of the table $listChecks: the asks of the maintainer still open
      (tools\item.ps1 asks -Summary, docs/axKit/working-process.md section 4); the target dates of the open items, not
      ok while one is past its date or late on the timeline, expected after it by the estimates of the work before it
      (tools\item.ps1 list -Field Due -Summary); the items without a component (tools\item.ps1 components -Check);
      the order of work, "order of work: ok" or the count of its faults (tools\item.ps1 plan -Check over every open
      item: no Stage in a release that has stages, a wait on a later stage, Build while waiting, one Order twice in a
      stage), a line that is said and never makes the session ask.
    - tools\sync-repos.ps1 -Status: the management lists and the reports clone, fetched and compared, nothing
      committed, pulled or pushed; a line for each.
    - reports: tools\reports-check.ps1: the reports on GitHub against the items of the priorities list (CLAUDE.md
      rule 9).
    - outside reports: tools\outside-check.ps1: no item from an outside report worked on without the maintainer's
      signed approval.
    - outside programs: tools\upstream.ps1: the outside programs' versions against the ones the checks last passed
      with (rule 12).
    - The one-line checks of the repository, rows of the table $closingChecks: tools\health.ps1 -Summary, what rose or
      fell in the pushes' health numbers since the last release, not ok when a rule or a security rule lost its test;
      tools\release-steps.ps1 -Summary, for the newest release of the record, once its tag is made, the steps of its
      checklist done after the tag (the Store) and not recorded, ok when none is owed; tools\keep-conversations.ps1
      -Check, whether every record of axKit's conversations is in the copy Claude Code never clears and when that copy
      was made, not ok while it is behind.

  A one-line check is a row of a table run by one function: the script's own line as it is, ok when the script ends
  with 0; a new check of that kind is a new row.

  It commits nothing and pushes nothing, here or beside; what it changes is what a fetch changes, the remote-tracking
  branches of this repository and of the two beside it. Run twice, it says the same twice. Without the network it says
  so in one line and goes on with what was fetched last; a folder that is not beside the repository is said and passed
  over. Under a line that asks for something, the owning script's own lines follow, indented, with the folder above
  the repository written as "..": no path of the computer is printed.

  Exit code 0 when nothing is asked, 1 when a line says what to do. The script stays ASCII (Windows PowerShell 5.1
  reads it as ANSI).

.EXAMPLE
  .\tools\session-start.ps1

.ROLE
  Group: session
  For: coordinator, scripts
  Example: .\tools\session-start.ps1
#>
[CmdletBinding()]
param()

# git and the scripts below write to stderr without failing; their exit codes are the check.
$ErrorActionPreference = 'Continue'

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $here
$above = Split-Path -Parent $root
$engine = (Get-Process -Id $PID).Path
$script:asked = $false

# One line of another script as this one prints it: the folder above the repository as "..", the profile as "~".
function Format-Line([string]$text) {
    $shown = $text.Replace($above, '..')
    if ($env:USERPROFILE) { $shown = $shown.Replace($env:USERPROFILE, '~') }
    return $shown.Trim()
}

# Runs one of the session's scripts in a process of its own, so that its exit, its error preference and its output
# stay its own. Gives its exit code and its lines; -1 when it could not be started.
function Invoke-Check([string]$name, [string[]]$options) {
    $path = Join-Path $here $name
    if (-not (Test-Path -LiteralPath $path)) {
        return [pscustomobject]@{ Code = -1; Lines = @("tools\$name is missing") }
    }
    $words = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $path) + @($options | Where-Object { $_ })
    # Outside call, program, powershell: runs a script of this repository's tools folder and reads its lines.
    $lines = @(& $engine @words 2>&1 | ForEach-Object { "$_" } | Where-Object { $_.Trim() })
    return [pscustomobject]@{ Code = $LASTEXITCODE; Lines = $lines }
}

function Write-Asked([string]$line, [string[]]$details) {
    $script:asked = $true
    Write-Host $line
    foreach ($detail in @($details | Where-Object { $_ })) { Write-Host "  $(Format-Line $detail)" }
}

function Get-Plural([int]$count, [string]$one, [string]$many) {
    if ($count -eq 1) { return "1 $one" }
    return "$count $many"
}

# The checks whose answer is one line of their own script, printed as it is. A row: Run, the script with its options;
# Starts, the beginning of its line ('^' and the line's first words and colon, which the lines below say too); Last,
# the last line that starts so in place of the first; Lists, a script that reads the priorities list, whose absence is
# passed over; Named, the command as a line names it; Asks, whether a line that is not ok makes the session ask (the
# order of work does not: its line is said and the session goes on, the brief of 2026-12-25).
$listChecks = @(
    [pscustomobject]@{ Run = { Invoke-Check 'item.ps1' @('asks', '-Summary') }; Starts = '^asks of the maintainer: '; Last = $false; Lists = $true; Named = 'tools\item.ps1 asks'; Asks = $true },
    [pscustomobject]@{ Run = { Invoke-Check 'item.ps1' @('list', '-Field', 'Due', '-Summary') }; Starts = '^target dates: '; Last = $false; Lists = $true; Named = 'tools\item.ps1 list -Field Due'; Asks = $true },
    [pscustomobject]@{ Run = { Invoke-Check 'item.ps1' @('components', '-Check') }; Starts = '^components: '; Last = $true; Lists = $true; Named = 'tools\item.ps1 components -Check'; Asks = $true },
    [pscustomobject]@{ Run = { Invoke-Check 'item.ps1' @('plan', '-Check') }; Starts = '^order of work: '; Last = $true; Lists = $true; Named = 'tools\item.ps1 plan -Check'; Asks = $false }
)
$closingChecks = @(
    [pscustomobject]@{ Run = { Invoke-Check 'health.ps1' @('-Summary') }; Starts = '^health: '; Last = $false; Lists = $false; Named = 'tools\health.ps1 -Summary'; Asks = $true },
    [pscustomobject]@{ Run = { Invoke-Check 'release-steps.ps1' @('-Summary') }; Starts = '^release steps: '; Last = $false; Lists = $false; Named = 'tools\release-steps.ps1 -Summary'; Asks = $true },
    [pscustomobject]@{ Run = { Invoke-Check 'keep-conversations.ps1' @('-Check') }; Starts = '^conversations: '; Last = $false; Lists = $false; Named = 'tools\keep-conversations.ps1 -Check'; Asks = $true }
)

# Runs one row: its line as it is, ok when the script ends with 0 and asked when it ends otherwise (a row without Asks:
# said, not asked); without the line, the lists' absence passed over (a row with Lists), or else the script said not to
# have run to its end, its lines under.
function Write-OneLineCheck($check) {
    $result = & $check.Run
    $words = $check.Starts.TrimStart('^').TrimEnd(' ').TrimEnd(':')
    $matching = @($result.Lines | Where-Object { $_ -match $check.Starts })
    $found = @(if ($check.Last) { $matching | Select-Object -Last 1 } else { $matching | Select-Object -First 1 })
    if ($found.Count -eq 1 -and ($result.Code -eq 0 -or -not $check.Asks)) {
        Write-Host (Format-Line $found[0])
    } elseif ($found.Count -eq 1) {
        Write-Asked (Format-Line $found[0]) @()
    } elseif ($check.Lists -and (($result.Lines -join ' ') -match 'the priorities list is not beside this repository')) {
        Write-Host "${words}: the lists are not beside this repository: passed over."
    } elseif (-not $check.Asks) {
        Write-Host "${words}: $($check.Named) did not run to its end: run it by itself"
    } else {
        Write-Asked "${words}: $($check.Named) did not run to its end: run it by itself" $result.Lines
    }
}

# ---- the code: fetch, then main against origin/main ----

$branch = "$(& git -C $root rev-parse --abbrev-ref HEAD 2>$null)".Trim()
# Outside call, program, git: fetches origin, the one network contact of this check.
& git -C $root fetch -q origin 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Host 'fetch: origin could not be reached (the network is away, or git is not signed in): what follows compares with origin/main as it was fetched last.'
}

& git -C $root rev-parse --verify -q main 2>&1 | Out-Null
$hasMain = $LASTEXITCODE -eq 0
& git -C $root rev-parse --verify -q origin/main 2>&1 | Out-Null
$hasOrigin = $LASTEXITCODE -eq 0
if (-not $hasMain -or -not $hasOrigin) {
    Write-Host 'code: this clone has no main or no origin/main to compare: not checked.'
} else {
    $behind = [int]"$(& git -C $root rev-list --count main..origin/main 2>$null)".Trim()
    if ($behind -gt 0) {
        $how = if ($branch -eq 'main') { 'git pull --ff-only' } else { 'git fetch origin main:main' }
        Write-Asked "code: main is $(Get-Plural $behind 'commit' 'commits') behind origin/main: $how" @()
    } else {
        Write-Host 'code: main has everything of origin/main: ok'
    }
    if ($branch -and $branch -ne 'main' -and $branch -ne 'HEAD') {
        $lacking = [int]"$(& git -C $root rev-list --count HEAD..origin/main 2>$null)".Trim()
        if ($lacking -gt 0) {
            Write-Asked "code: the branch $branch lacks $(Get-Plural $lacking 'commit' 'commits') of origin/main: merge or rebase before new work" @()
        } else {
            Write-Host "code: the branch $branch has everything of origin/main: ok"
        }
    }
}

# ---- the worktrees: work finished on a branch beside and never brought into main ----
# Work that lands on a branch in a worktree beside this one and is never brought would be believed undone, and its
# items would be built a second time. But a bring (tools\bring.ps1) stages a builder's work with cherry-pick -n, so git
# never sees a brought worktree's commits on main: one line a worktree named 84 finished builders at every start
# (2026-12-22). So the line is one, from the record of brings bring.ps1 keeps (tools\bring-record.ps1): how many
# worktrees hold work main lacks, how many the record says were brought (the maintainer may remove them), how many were
# made before the record began, and by name only those made since and not brought, the only ones that ask. Every name
# goes to worktrees.txt in the folder of the outputs (tools\work-folders.ps1), which the line names.

if ($hasMain) {
    $helpers = @('ordinal.ps1', 'tracking-lines.ps1', 'work-folders.ps1', 'bring-record.ps1')
    $missing = @($helpers | Where-Object { -not (Test-Path -LiteralPath (Join-Path $here $_)) })
    if ($missing.Count -gt 0) {
        Write-Asked "worktrees: tools\$($missing[0]) is missing: not checked" @()
    } else {
        foreach ($helper in $helpers) { . (Join-Path $here $helper) }
        $worktreeList = Join-Path (Get-OutputsFolder) 'worktrees.txt'
        $summary = Get-WorktreesSummary $root $worktreeList '%TEMP%\axkit-work\worktrees.txt'
        if ($summary.Asked) { Write-Asked $summary.Line @() } else { Write-Host $summary.Line }
    }
}

# ---- the build: what GitHub made of origin/main's newest commit ----
# A push is not done when git takes it: the build on GitHub runs the page checks under another PowerShell and the
# tests on another computer. Were nothing to look, a build that fails there would go unseen while the pushes go on.
# So the session looks.

if ($hasOrigin) {
    if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
        Write-Host 'build: gh is not on this computer: GitHub''s build of origin/main is not asked.'
    } else {
        $tip = "$(& git -C $root rev-parse origin/main 2>$null)".Trim()
        # Outside call, program, gh: asks GitHub how the build of origin/main's newest commit ended. The repository is
        # named, as release.ps1 and tools\sign-release.ps1 name it: without --repo gh asks the folder it is run from.
        $answered = "$(& gh run list --repo KyleKeane/AxKit --workflow build.yml --commit $tip --limit 1 --json status,conclusion,databaseId 2>$null)".Trim()
        $built = $null
        if ($LASTEXITCODE -eq 0 -and $answered) {
            try { $built = @($answered | ConvertFrom-Json)[0] } catch { $built = $null }
        }
        if (-not $built -or -not "$($built.status)") {
            Write-Host 'build: GitHub has no build of origin/main''s newest commit, or could not be asked: not checked.'
        } elseif ("$($built.status)" -ne 'completed') {
            Write-Host "build: GitHub's build of origin/main is $($built.status): ok"
        } elseif ("$($built.conclusion)" -eq 'success') {
            Write-Host 'build: GitHub''s build of origin/main passed: ok'
        } else {
            Write-Asked "build: GitHub's build of origin/main ended with $($built.conclusion): read it with gh run view $($built.databaseId) --repo KyleKeane/AxKit --log-failed and repair it before anything else is pushed" @()
        }
    }
}

# ---- main's protection on GitHub ----
# The hard blocks (docs/axKit/working-process.md section 3): a force push to main or its deletion is refused by GitHub
# itself, for admins too, so that no session's mistake can rewrite what was released. Classic branch protection is
# read first; a main without it is asked for the rules of a ruleset that apply to it. Reading the protection takes the
# owner's rights, which the maintainer's gh has; nothing is changed (a change is his, in the repository's settings).

# What GitHub's answer lacks: one phrase per missing piece, none when main is held. $classic is the branch protection
# as GitHub gives it, or $null when main has none; $rules the rules of rulesets that apply to main.
function Get-ProtectionGaps($classic, $rules) {
    $gaps = @()
    if ($classic) {
        if ($classic.allow_force_pushes.enabled) { $gaps += 'force pushes are allowed' }
        if ($classic.allow_deletions.enabled) { $gaps += 'deletion is allowed' }
        if (-not $classic.enforce_admins.enabled) { $gaps += 'admins are not included' }
        return $gaps
    }
    $types = @($rules | ForEach-Object { "$($_.type)" })
    if ($types -notcontains 'non_fast_forward') { $gaps += 'force pushes are allowed' }
    if ($types -notcontains 'deletion') { $gaps += 'deletion is allowed' }
    return $gaps
}

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    Write-Host 'main''s protection: gh is not on this computer: not checked.'
} else {
    # Outside call, program, gh: reads main's branch protection on GitHub; read only.
    $answer = (@(& gh api repos/KyleKeane/AxKit/branches/main/protection 2>&1 | ForEach-Object { "$_" }) -join "`n").Trim()
    $protectionCode = $LASTEXITCODE
    $classic = $null
    $rules = @()
    $known = $false
    if ($protectionCode -eq 0 -and $answer.StartsWith('{')) {
        try { $classic = $answer | ConvertFrom-Json; $known = $true } catch { $known = $false }
    } elseif ($answer -match 'Branch not protected') {
        # Outside call, program, gh: reads the rules of the rulesets that apply to main; read only.
        $ruleAnswer = (@(& gh api repos/KyleKeane/AxKit/rules/branches/main 2>&1 | ForEach-Object { "$_" }) -join "`n").Trim()
        if ($LASTEXITCODE -eq 0 -and $ruleAnswer.StartsWith('[')) {
            try { $rules = @($ruleAnswer | ConvertFrom-Json); $known = $true } catch { $known = $false }
        }
    }
    if (-not $known) {
        Write-Host 'main''s protection: GitHub could not be asked (no network, gh signed out, or no owner''s rights): not checked.'
    } else {
        $gaps = @(Get-ProtectionGaps $classic $rules)
        $how = if ($classic) { 'branch protection' } else { 'a ruleset' }
        if ($gaps.Count -eq 0) {
            Write-Host "main's protection: $how refuses force pushes and deletion, admins included: ok"
        } else {
            Write-Asked "main's protection on GitHub lacks: $($gaps -join ', '): the maintainer sets it in the repository's Settings, Branches or Rules, for main (no force pushes, no deletion, no bypass for admins)" @()
        }
    }
}

# ---- the guard in Claude Code's settings ----
# tools\hooks\claude-guard.ps1 refuses what an agent never does (G1 to G12, tools\hooks\claude-guard.json); it holds only
# while .claude\settings.json runs it before every tool call, failing closed. The maintainer installs that file; until
# he has, this line says so every session (GuardTests holds the entry's shape either way). A table that does not read
# (missing, not JSON, no rows) makes the guard let every call pass, so that it never locks a session out; a second line
# says so, not ok (otherwise it would pass silently).

$installed = $false
$settingsFile = Join-Path $root '.claude\settings.json'
if (Test-Path -LiteralPath $settingsFile) {
    try {
        $settings = [IO.File]::ReadAllText($settingsFile) | ConvertFrom-Json
        foreach ($entry in @($settings.hooks.PreToolUse)) {
            foreach ($hook in @($entry.hooks)) {
                $named = "$($hook.command) $(@($hook.args) -join ' ')"
                if ($named -match 'tools/hooks/claude-guard\.ps1' -and "$($hook.onFailure)" -eq 'block') { $installed = $true }
            }
        }
    } catch {
        $installed = $false
    }
}
$guardTable = $null
try {
    $guardTable = [IO.File]::ReadAllText((Join-Path $here 'hooks\claude-guard.json')) | ConvertFrom-Json
} catch {
    $guardTable = $null
}
if (-not $guardTable -or @($guardTable.rows).Count -eq 0 -or -not ($guardTable.rows -is [array])) {
    Write-Asked 'guard: the table tools\hooks\claude-guard.json does not read: every call passes unchecked' @()
}
if ($installed) {
    Write-Host 'guard: installed in .claude/settings.json: ok'
} else {
    Write-Asked 'guard: NOT installed: the hook''s entry is missing from .claude/settings.json (the maintainer puts it back from git: the file is tracked, and tools\hooks\claude-guard-settings.json holds the entry)' @()
}

# ---- the computer's setup ----
# tools\new-computer.ps1 -Check: the programs, gh's sign-in, git's identity and hooks, the repositories beside this
# one, NVDA's add-on and the folders of the work. A computer set up by half says so here, at every session, and not at
# the first release (the maintainer, 2026-12-16: easy to move to a new computer).

$computer = Invoke-Check 'new-computer.ps1' @('-Check')
if ($computer.Code -eq 0) {
    Write-Host 'computer: set up for development: ok'
} else {
    $summary = @($computer.Lines | Where-Object { $_ -match '^computer: ' } | Select-Object -Last 1)
    $said = if ($summary.Count -eq 1) { $summary[0] } else { 'computer: tools\new-computer.ps1 -Check did not run to its end' }
    Write-Asked "${said}: run tools\new-computer.ps1" @($computer.Lines | Where-Object { $_ -notmatch ': ok$' -and $_ -notmatch '^computer: ' -and $_ -notmatch 'passed over\.$' })
}

# ---- the one-line checks of the priorities list ----
# The asks of the maintainer: a step only he takes (a command, a decision, a hearing) is written in the asks list beside
# the priorities (tools\item.ps1 ask) and stays open until it is confirmed (answered), so that a request made while he
# was away is never lost in a scrolled reply (his ask of 2026-12-03).
# The target dates: an item may carry a date it is meant to be done by, its Due (the maintainer, 2026-12-02: "help flag
# up things that are time sensitive and request an update"): every dated open item with its days, not ok while one is
# past its date or late on the timeline (docs/axList/SPEC.md TK-4.13: the open items laid end to end by their
# estimates; tools\item.ps1 timeline).
# The components: every item, open or archived, with no Component or one not on the list (docs/axKit/plan.md, phase 2,
# lock 7). The order of work: the checks of tools\item.ps1 plan -Check over every open item (the maintainer, 2026-12-25:
# "ensure that all of these sequencing decisions are being enforced with tags or tooling"), said and never asked. Each
# line is tools\item.ps1's own, as it is.

foreach ($check in $listChecks) { Write-OneLineCheck $check }

# ---- the repositories beside this one, as they stand ----

$sync = Invoke-Check 'sync-repos.ps1' @('-Status')
$named = 0
foreach ($line in $sync.Lines) {
    if ($line -notmatch '^(axkit-[a-z]+): (.*)$') { continue }
    $named++
    $name = $Matches[1]
    $said = $Matches[2].TrimEnd('.')
    if ($said -eq 'up to date') {
        Write-Host "${name}: ok"
    } elseif ($said -match 'not beside this repository') {
        Write-Host "${name}: not beside this repository: passed over."
    } elseif ($said -match 'could not fetch') {
        Write-Host "${name}: origin could not be reached: not checked."
    } elseif ($said -match 'to pull|to push|changed') {
        Write-Asked "${name}: $(Format-Line $said): run tools\sync-repos.ps1" @()
    } else {
        Write-Asked "${name}: $(Format-Line $said): look in that folder" @()
    }
}
if ($named -eq 0) {
    Write-Asked 'lists: tools\sync-repos.ps1 -Status said nothing of the repositories beside this one: run it by itself' $sync.Lines
}

# ---- the reports against the priorities list ----
# The two phrases looked for below, "the priorities list is not where it was looked for" and "GitHub could not be
# asked", are tools\reports-check.ps1's own words for its exit code 2, to the letter (were other words looked for, a
# clone without the lists would be told that the check "did not run to its end"). A change to them there is made here
# too.

$reports = Invoke-Check 'reports-check.ps1' @()
$text = $reports.Lines -join ' '
if ($reports.Code -eq 0) {
    $counts = if ($text -match '\(([^)]*)\)') { " ($($Matches[1]))" } else { '' }
    Write-Host "reports: the reports and the list agree${counts}: ok"
} elseif ($reports.Code -eq 1) {
    $new = @($reports.Lines | Where-Object { $_ -match '^Reports: new:' }).Count
    $close = @($reports.Lines | Where-Object { $_ -match '^Reports: close it:' }).Count
    $open = @($reports.Lines | Where-Object { $_ -match '^Reports: (item|entry) open:' }).Count
    $parts = @()
    if ($new -gt 0) { $parts += "$(Get-Plural $new 'open report' 'open reports') without an entry: read it and write its entry in the outside reports list (tools\outside-report.ps1)" }
    if ($close -gt 0) { $parts += "$(Get-Plural $close 'open report' 'open reports') whose item or entry is finished: answer it and close it" }
    if ($open -gt 0) { $parts += "$(Get-Plural $open 'closed report' 'closed reports') whose item or entry is not finished: finish it" }
    if ($parts.Count -eq 0) { $parts += 'tools\reports-check.ps1 names a disagreement: act on each line' }
    Write-Asked "reports: $($parts -join '; ')" $reports.Lines
} elseif ($text -match 'the priorities list is not where it was looked for') {
    Write-Host 'reports: the priorities list is not beside this repository: not checked.'
} elseif ($text -match 'GitHub could not be asked') {
    Write-Host 'reports: GitHub could not be asked (gh missing, signed out, or no network): not checked.'
} else {
    Write-Asked 'reports: tools\reports-check.ps1 did not run to its end: run it by itself' @()
}

# ---- the outside reports: nothing from outside worked on without the maintainer's signed approval ----

$outside = Invoke-Check 'outside-check.ps1' @()
if ($outside.Code -eq 0) {
    $said = @($outside.Lines | Where-Object { $_ -match '^Outside reports: ' } | Select-Object -Last 1)
    $detail = if ($said.Count -eq 1) { $said[0] -replace '^Outside reports: ', '' -replace '\.$', '' } else { 'checked' }
    Write-Host "outside reports: ${detail}: ok"
} else {
    Write-Asked 'outside reports: an item from outside has no valid approval of yours: nothing is done on it; move it to the outside reports list or ask for the approval' $outside.Lines
}

# ---- the outside programs ----

$upstream = Invoke-Check 'upstream.ps1' @()
$changed = @($upstream.Lines | Where-Object { $_ -match '^Changed: ' } | Select-Object -First 1)
if ($upstream.Code -eq 0) {
    Write-Host 'outside programs: none changed: ok'
} elseif ($upstream.Code -eq 1 -and $changed.Count -eq 1) {
    $names = ($changed[0] -replace '^Changed: ', '') -replace '\. Run .*$', ''
    Write-Asked "outside programs: changed: ${names}: run tools\upstream.ps1 -Verify before other work" @($upstream.Lines | Where-Object { $_ -match ': changed$' })
} else {
    Write-Asked 'outside programs: tools\upstream.ps1 did not run to its end: run it by itself' @($upstream.Lines | Select-Object -Last 3)
}

# ---- the one-line checks of the repository ----
# The health of the repository over time (tools\health.ps1 -Summary): what rose or fell since the last release in the
# numbers the pushes write down (owed hearings, rules held by nothing, the security rules without a test, the size of
# things); not ok only when a rule or a security rule lost its holder.
# The steps of the newest release done after its tag (tools\release-steps.ps1 -Summary): for the newest release of
# docs/axKit/release-record.json, once its tag is made, the steps of its checklist done by hand after the tag (the
# Store) and not recorded; not ok while one is owed (the maintainer, 2026-12-19: release work documented and enforced
# with a checklist).
# The copy of the conversations (tools\keep-conversations.ps1 -Check): Claude Code deletes its records after a time, so
# not ok while one is not in the copy (the maintainer, 2027-01-01). Each line is its script's own, as it is.

foreach ($check in $closingChecks) { Write-OneLineCheck $check }

if ($script:asked) { exit 1 }
exit 0
