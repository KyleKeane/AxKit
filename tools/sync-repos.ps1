<#
.SYNOPSIS
  Syncs the two repositories that sit beside this one on the maintainer's computer: axkit-reports, the clone of the
  reports repository (private; the issue forms, the workflow, the blocklist), and axkit-management, the private axTask
  lists (the maintainer's priorities and the lists beside them). Each is fetched, pulled fast-forward and
  pushed; the management lists are committed first, as one dated commit, since axTask writes them, and the copy of
  the assistant's memory in that repository's folder .memory is brought up to date before that. git runs this on
  every push of the code repository through the pre-push hook (tools/hooks/pre-push, installed once per clone with
  "git config core.hooksPath tools/hooks"), so that a push of the code never leaves the lists or the reports clone
  behind, and release.ps1 refuses to run until that hook is installed. A folder that is not there is skipped with one
  line, so a clone of the code alone works.

.DESCRIPTION
  The folders are found by name beside this repository, <parent>\axkit-reports and <parent>\axkit-management
  (docs/axKit/development-environment.md section 4). For each one that exists:
    1. git fetch origin;
    2. axkit-management only: every change is committed as "Lists as of <date> <time>". axTask's files change on
       every edit of a list, and that churn is a backup's job. axkit-reports is never committed here: a change to
       its forms, workflow or blocklist gets a message of its own by hand, and uncommitted changes are only named;
    3. git pull --ff-only; a history that has diverged, or local changes in the way, are named and left for a hand
       merge in that folder. Nothing is ever forced;
    4. git push when the branch is ahead of origin.
  Before the lists are committed, tools\health.ps1 -Write adds the line of health numbers of the commit pushed to
  the management repository (health\health.jsonl).
  One line per repository says what happened. The exit code is 1 when a repository could not be synced and 0
  otherwise; the hook ignores it, so a sibling's trouble is printed and never stops a push of the code.

.EXAMPLE
  .\tools\sync-repos.ps1            sync both
  .\tools\sync-repos.ps1 -Status    fetch and say where each stands; commit, pull and push nothing

.ROLE
  Group: session
  For: coordinator, scripts
  Example: .\tools\sync-repos.ps1 -Status
#>
[CmdletBinding()]
param([switch]$Status)

# Native commands write progress and refusals to stderr; under Stop, Windows PowerShell would turn the first such line
# into an exception. Here every git call is followed by a look at its exit code instead.
$ErrorActionPreference = 'Continue'

# git gives a hook's process GIT_DIR and its kin. Inherited, they point every git call below at the repository whose
# hook is running, whatever folder -C names: a push from a worktree would commit the code repository's index as the
# management lists and push it. They are removed here, so that -C alone says which repository.
foreach ($name in 'GIT_DIR', 'GIT_WORK_TREE', 'GIT_INDEX_FILE', 'GIT_COMMON_DIR', 'GIT_PREFIX', 'GIT_OBJECT_DIRECTORY', 'GIT_ALTERNATE_OBJECT_DIRECTORIES', 'GIT_NAMESPACE') {
    [Environment]::SetEnvironmentVariable($name, $null)
}

# The siblings sit beside the main checkout. From a worktree (the cleanup run works in one under the scratchpad), the
# common git directory names that checkout; without git's answer, the folder above this script's repository is used.
$common = (& git -C $PSScriptRoot rev-parse --path-format=absolute --git-common-dir 2>$null | Select-Object -First 1)
$checkout = if ($common) { Split-Path $common -Parent } else { Split-Path $PSScriptRoot -Parent }
$parent = Split-Path $checkout -Parent
$script:failed = $false

function Invoke-Git {
    # Runs git in the folder, quietly, and returns $true when it succeeded; the output is kept in $script:gitOutput.
    param([string]$Path, [string[]]$Arguments)
    $script:gitOutput = @(& git -C $Path @Arguments 2>&1 | ForEach-Object { "$_" })
    return ($LASTEXITCODE -eq 0)
}

function Sync-Sibling {
    param([string]$Name, [bool]$CommitLists)

    $path = Join-Path $parent $Name
    if (-not (Test-Path -LiteralPath (Join-Path $path '.git'))) {
        Write-Host "${Name}: not beside this repository, skipped."
        return
    }

    # Two proofs before anything is touched: git answers for this very folder, and origin is the repository of that
    # name. Either failing means a wrong repository would be committed and pushed; nothing is done instead.
    [void](Invoke-Git $path @('rev-parse', '--show-toplevel'))
    $top = ($script:gitOutput -join '').Trim()
    if (-not $top -or [IO.Path]::GetFullPath($top).TrimEnd('\') -ine [IO.Path]::GetFullPath($path).TrimEnd('\')) {
        Write-Host "${Name}: git answers for '$top', not for $path. Nothing was changed."
        $script:failed = $true
        return
    }
    [void](Invoke-Git $path @('remote', 'get-url', 'origin'))
    if (($script:gitOutput -join '') -notmatch [regex]::Escape($Name)) {
        Write-Host "${Name}: origin is '$($script:gitOutput -join '')', not a repository of that name. Nothing was changed."
        $script:failed = $true
        return
    }

    $said = @()
    if (-not (Invoke-Git $path @('fetch', '-q', 'origin'))) {
        Write-Host "${Name}: could not fetch origin ($($script:gitOutput -join ' ')). Nothing was changed."
        $script:failed = $true
        return
    }

    [void](Invoke-Git $path @('rev-parse', '--abbrev-ref', 'HEAD'))
    $branch = ($script:gitOutput -join '').Trim()
    [void](Invoke-Git $path @('status', '--porcelain'))
    $changed = @($script:gitOutput | Where-Object { $_ })

    if ($changed.Count -gt 0) {
        if ($CommitLists -and -not $Status) {
            $stamp = Get-Date -Format 'yyyy-MM-dd HH:mm'
            $ok = (Invoke-Git $path @('add', '-A')) -and (Invoke-Git $path @('commit', '-q', '-m', "Lists as of $stamp"))
            if (-not $ok) {
                Write-Host "${Name}: could not commit the changed lists ($($script:gitOutput -join ' '))."
                $script:failed = $true
                return
            }
            $said += "$($changed.Count) file(s) committed as 'Lists as of $stamp'"
            $changed = @()
        } elseif ($CommitLists) {
            $said += "$($changed.Count) file(s) changed since the last backup"
        } else {
            $said += "$($changed.Count) file(s) changed and not committed (a change here gets its own message by hand)"
        }
    }

    # Behind and ahead of origin's branch; a branch origin does not have yet counts as ahead.
    $behind = 0
    $ahead = 1
    if (Invoke-Git $path @('rev-parse', '--verify', '-q', "origin/$branch")) {
        [void](Invoke-Git $path @('rev-list', '--count', "HEAD..origin/$branch"))
        $behind = [int]($script:gitOutput -join '').Trim()
        [void](Invoke-Git $path @('rev-list', '--count', "origin/$branch..HEAD"))
        $ahead = [int]($script:gitOutput -join '').Trim()
    }

    if ($Status) {
        if ($behind -gt 0) { $said += "$behind commit(s) to pull" }
        if ($ahead -gt 0) { $said += "$ahead commit(s) to push" }
        if ($said.Count -eq 0) { $said += 'up to date' }
        Write-Host "${Name}: $($said -join '; ')."
        return
    }

    if ($behind -gt 0) {
        if (Invoke-Git $path @('pull', '-q', '--ff-only', 'origin', $branch)) {
            $said += "pulled $behind commit(s)"
        } else {
            Write-Host "${Name}: origin has $behind commit(s) this computer has not, and they could not be brought in by a fast-forward (the histories have diverged, or changed files stand in the way). Merge by hand in $path. Not pushed."
            $script:failed = $true
            return
        }
    }

    if ($ahead -gt 0) {
        if (Invoke-Git $path @('push', '-q', '-u', 'origin', $branch)) {
            $said += "pushed $ahead commit(s)"
        } else {
            Write-Host "${Name}: could not push ($($script:gitOutput -join ' '))."
            $script:failed = $true
            return
        }
    }

    if ($said.Count -eq 0) { $said += 'up to date' }
    Write-Host "${Name}: $($said -join '; ')."
}

# The done items of the priorities list move into the Archive before the lists are committed (tools\item.ps1 archive;
# the maintainer's ask of 2026-11-23: what is done is no longer in the list). Not with -Status, which changes nothing.
$prioritiesList = Join-Path $parent 'axkit-management\priorities'
if (-not $Status -and (Test-Path -LiteralPath $prioritiesList)) {
    & (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) 'item.ps1') archive
}

# The assistant's memory is copied into the management repository before the lists are committed (the maintainer's
# decision, 2026-12-16; tools\work-folders.ps1 says how), so that the copy goes to GitHub with them at every push and
# a new computer has it with its clone. Not with -Status, which changes nothing.
if (-not $Status) {
    . (Join-Path $PSScriptRoot 'siblings.ps1')
    . (Join-Path $PSScriptRoot 'work-folders.ps1')
    Write-Host (Copy-Memory)
}

# The line of numbers for the commit pushed (tools\health.ps1): written into the management repository before its lists
# are committed, so that it goes to GitHub with them. It never fails and never holds a push up. Not with -Status.
if (-not $Status) {
    & (Join-Path $PSScriptRoot 'health.ps1') -Write
}

Sync-Sibling -Name 'axkit-management' -CommitLists $true
Sync-Sibling -Name 'axkit-reports' -CommitLists $false

# The reports on GitHub against the items of the priorities list (tools/reports-check.ps1): said with every push, so
# that a new report, a report to close or an item left open is never a matter of memory. It informs only: its exit
# code is not this script's.
if (-not $Status) {
    & (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) 'reports-check.ps1')
}

if ($script:failed) { exit 1 }
exit 0
