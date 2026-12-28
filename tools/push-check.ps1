<#
.SYNOPSIS
  What a push must pass before anything leaves the computer, run by the pre-push hook: every commit names its item,
  no commit holds personal data or a secret, the quick checks pass and the packages are the allowed ones. The tests
  are not run here: GitHub's build runs every one of them after the push.

.DESCRIPTION
  The maintainer's decision of 2026-12-16 (docs/axKit/process.json, the moment "push"): GitHub's build is the one
  full run of the tests. Until then this script ran the test projects on a fresh copy of HEAD before every push,
  about 25 minutes on the development computer, and GitHub's build then ran the same tests in 8 minutes; of its last
  hundred runs one failed. A build that fails is read (tools\push-and-watch.ps1 waits for it and tools\session-start.ps1
  names it) and mended with the next commit, and release.ps1 refuses a main whose build is not a success, so a failing
  test cannot reach a release.

  What stays here is what GitHub's build would find too late or not at all, in this order:
    - where the priorities list is beside the repository: every commit of the push that is no merge names its item
      on a line of its own (CLAUDE.md rule 9), with the passes of the commit-msg hook (tools\item-of-commit.ps1). The
      hook asks it at the commit, but only where it is installed and not past --no-verify; a commit without the line
      is named and the push refused; then each open item the push's "Item:" lines work on is named with its Done
      when line, said and never refused, so that finished work is closed in the same turn;
    - tools\privacy-scan.ps1: no commit of the push, in its message or in a line it adds, holds an e-mail address,
      a path into a Windows account, a GitHub token or a private key (rule 6). The repository is public, so this one
      rule cannot wait for GitHub;
    - tools\pages.ps1 -Check, the quick checks, the one list of them: a stale page was the most frequent cause of a
      failed build, and they take about a minute;
    - tools\packages.ps1 -Resolved: every package MSBuild resolves for the whole solution, direct and transitive,
      against the allowed list tests\packages-allowed.json (the hard blocks of 2026-12-03).
  What was pushed is what lies between the remote's main and HEAD. The quick checks and the packages read the files
  as they stand in the working tree: a change not committed, or a file never added under src, tests, tools or docs,
  is named, since GitHub will not have it. Exit code 0 when all passed, 1 when one failed, with its lines. The run
  takes about two minutes. The script stays ASCII (Windows PowerShell 5.1 reads it as ANSI).

.EXAMPLE
  .\tools\push-check.ps1

.ROLE
  Group: helper
  For: scripts
  Example: .\tools\push-check.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)

# The time of the check, for the log of times (tools\time-log.ps1, printed by tools\times.ps1; the maintainer's yes
# of 2026-12-21). The checks below leave by exit at four places, so the script runs itself once more as a script
# called from here, where an exit ends that call alone, and writes its one line afterwards, whatever the answer was.
# The second run sees the variable of the first and goes straight on. Write-TimeLine never fails and never prints.
if (-not $pushCheckTimed) {
    $pushCheckTimed = $true
    $pushStarted = Get-Date
    & $MyInvocation.MyCommand.Path
    $pushCode = $LASTEXITCODE
    # Only where the helpers are, and nothing here may change the check's answer: any error is passed over.
    try {
        if (Test-Path -LiteralPath (Join-Path $root 'tools\time-log.ps1')) {
            . (Join-Path $root 'tools\siblings.ps1')
            . (Join-Path $root 'tools\work-folders.ps1')
            . (Join-Path $root 'tools\time-log.ps1')
            Write-TimeLine 'push' 'push check' $pushStarted ($pushCode -eq 0)
        }
    } catch { }
    exit $pushCode
}

# Outside call, program, git: whether the remote's main is known here.
& git -C $root rev-parse --verify -q origin/main 2>&1 | Out-Null
$remoteMain = $LASTEXITCODE -eq 0

# Rule 9 once more, for what the commit-msg hook did not see: a commit made where the hook is not installed (another
# clone, a worktree) or past it (--no-verify). Every commit of the push that is no merge names its item on a line of
# its own; the passes are the hook's (tools\item-of-commit.ps1): what git writes itself (a revert, a fixup) and the
# release script's commit. A merge is known by its two parents here, not by its words. Asked only where the lists are
# beside the repository, as the hook asks; whether the words name an item is the hook's to say, at the commit.
. (Join-Path $root 'tools\siblings.ps1')
if ($remoteMain -and (Test-Path -LiteralPath (Join-Path (Get-BesideFolder 'axkit-management') 'priorities'))) {
    # One record per commit: a record separator, the short name, then the message as it is.
    # Outside call, program, git: the messages of the commits of the push.
    $log = @(& git -C $root log origin/main..HEAD --no-merges '--format=%x1e%h%n%B' 2>$null) -join "`n"
    $unnamed = New-Object System.Collections.Generic.List[string]
    foreach ($record in $log.Split([char]0x1e)) {
        $lines = @($record -split "`n" | Where-Object { "$_".Trim() })
        if ($lines.Count -lt 2) { continue }
        $subject = "$($lines[1])".Trim()
        if ($subject -match '^(Revert "|fixup! |squash! |amend! )' -or $subject -match '^Release \d+\.\d+\.\d+$') { continue }
        if (@($lines | Where-Object { $_ -match '^\s*Item( done)?:\s*\S' }).Count -eq 0) { $unnamed.Add("$("$($lines[0])".Trim()) $subject") }
    }
    if ($unnamed.Count -gt 0) {
        Write-Host "Push check: $($unnamed.Count) commit(s) of this push name no item of the priorities list (CLAUDE.md rule 9):"
        $unnamed | ForEach-Object { Write-Host "  $_" }
        Write-Host "Give each its line, 'Item: <words of the item's title>', 'Item done: <words>' or 'Item: none, <the reason>': the newest commit with git commit --amend, an older one with a rebase. Nothing was pushed."
        exit 1
    }
    # The open items the push worked on, each with its Done when line: said, never refused, so that an item whose work
    # is finished is closed in the same turn (tools\items.ps1 Get-WorkedOpenItems). Nothing here may stop the push.
    try {
        . (Join-Path $root 'tools\items.ps1')
        $listItems = @(Get-ListItems (Join-Path (Get-BesideFolder 'axkit-management') 'priorities'))
        foreach ($worked in @(Get-WorkedOpenItems $listItems @($log.Split([char]0x1e)))) {
            $said = if ($worked.DoneWhen) { "Done when: $($worked.DoneWhen)" } else { 'no Done when line' }
            if ($said.Length -gt 160) { $said = $said.Substring(0, 157) + '...' }
            Write-Host "Push check: worked on, still open: $($worked.Title). $said If it holds: .\tools\item.ps1 done -Name '<words>' -Outcome Built."
        }
    } catch { }
}

# Rule 6: the commits themselves are read, before anything else that takes time.
& (Join-Path $root 'tools\privacy-scan.ps1')
if ($LASTEXITCODE -ne 0) {
    Write-Host 'Push check: the privacy scan above refused the commits; nothing was pushed.'
    exit 1
}

# What the working tree holds that the commits do not: the changes to files git knows, and the files never added
# under src, tests, tools and docs (what git ignores, bin and obj, is not among them). The checks below read the
# files as they stand, so GitHub, which has the commits alone, may judge differently: said, never refused (a source
# file that was never added let everything pass here on 2026-11-27, and the build on GitHub failed without it).
# Outside call, program, git: the state of the working tree.
$notCommitted = @(& git -C $root status --porcelain --untracked-files=no)
# Outside call, program, git: the files never added under the folders a build reads.
$neverAdded = @(& git -C $root status --porcelain --untracked-files=all -- src tests tools docs | Where-Object { "$_" -match '^\?\? ' } | ForEach-Object { "$_".Substring(3) })
if ($notCommitted.Count -gt 0) { Write-Host "Push check: the working tree has $($notCommitted.Count) change(s) not committed, which this push does not hold; GitHub's build tests the commits alone." }
if ($neverAdded.Count -gt 0) {
    $more = if ($neverAdded.Count -gt 20) { ", and $($neverAdded.Count - 20) more" } else { '' }
    Write-Host "Push check: $($neverAdded.Count) file(s) under src, tests, tools or docs were never added to git, so the push does not hold them: $((@($neverAdded | Select-Object -First 20)) -join ', ')$more. If the commits need one, add and commit it, or GitHub's build fails without it."
}

# The quick checks, every one of them, so that a push learns of all its stale pages at once; the list of them is
# tools\pages.ps1 -Check's alone.
& (Join-Path $root 'tools\pages.ps1') -Check
if ($LASTEXITCODE -ne 0) {
    Write-Host 'Push check: the quick checks above failed; nothing was pushed.'
    exit 1
}

# The packages as MSBuild resolves them (the hard blocks of 2026-12-03): a restore of the whole solution in locked
# mode, then every package it resolved, direct and transitive, against the allowed list, which the quick checks held
# to the lock files. A difference refuses the push.
& (Join-Path $root 'tools\packages.ps1') -Resolved
if ($LASTEXITCODE -ne 0) {
    Write-Host 'Push check: the packages MSBuild resolves are not the allowed list''s; nothing was pushed.'
    exit 1
}

Write-Host 'Push check: every check passed. The tests run on GitHub: read its build (tools\push-and-watch.ps1 waits for it).'
exit 0
