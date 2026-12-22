<#
.SYNOPSIS
  Where a repository beside this one is (axkit-management, axkit-reports, axkit-keys): one way, for every script.

.DESCRIPTION
  Dot-source it. Get-CheckoutFolder gives the main checkout, and Get-BesideFolder <name> the path of the folder of
  that name beside it. From a
  worktree (a branch's own folder anywhere, the scratchpad's included) git's common directory names the main
  checkout, so the lists are found there too; without git's answer, the folder above this script's repository is
  used. Were each script to find the folders its own way, from a worktree that is not beside the checkout some would
  find nothing and pass in silence. The script stays ASCII.

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\siblings.ps1
#>

# Whether the git hooks are installed in the clone at $Root (root CLAUDE.md rules 7 and 9): core.hooksPath names its
# tools\hooks, as tools/hooks or as the full path; in a worktree the setting is the checkout's, with the full path of
# the checkout's hooks, and those are the hooks that run there, so that passes too. test.ps1 and release.ps1 both ask
# it (were each to keep a copy, the copies could part: one could refuse a worktree).
function Test-HooksInstalled([string]$Root) {
    # A line git writes as an error must not end the caller's script under Stop (Windows PowerShell 5.1, with the
    # output redirected): the setting is this function's own, and an empty answer is the check.
    $ErrorActionPreference = 'Continue'
    $hooks = "$(git -C $Root config --get core.hooksPath)".Trim()
    if (-not $hooks) { return $false }
    $folder = if ([IO.Path]::IsPathRooted($hooks)) { $hooks } else { Join-Path $Root $hooks }
    $folder = [IO.Path]::GetFullPath($folder).TrimEnd('\')
    $installed = @([IO.Path]::GetFullPath((Join-Path $Root 'tools\hooks')).TrimEnd('\'))
    $common = "$(git -C $Root rev-parse --path-format=absolute --git-common-dir)".Trim()
    if ($common) {
        $installed += [IO.Path]::GetFullPath((Join-Path (Split-Path -Parent $common) 'tools\hooks')).TrimEnd('\')
    }
    return ($installed -icontains $folder)
}

function Get-CheckoutFolder {
    # The error stream is redirected below, and under the caller's Stop Windows PowerShell 5.1 would turn git's
    # first line on it ("not a git repository", in a folder without one) into a terminating error: the setting is
    # this function's own, and an empty answer is the check.
    $ErrorActionPreference = 'Continue'
    $common = (& git -C $PSScriptRoot rev-parse --path-format=absolute --git-common-dir 2>$null | Select-Object -First 1)
    if ($common) { return (Split-Path $common -Parent) }
    return (Split-Path $PSScriptRoot -Parent)
}

function Get-BesideFolder([string]$Name) {
    return (Join-Path (Split-Path (Get-CheckoutFolder) -Parent) $Name)
}
