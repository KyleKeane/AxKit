<#
.SYNOPSIS
Sets this clone up for development on a computer, or, with -Check, says what of the setup is missing: one line for
each thing, ending in ok or in what to do.

.DESCRIPTION
The maintainer, 2026-12-16: the development environment is to be easy to move to a new computer, "really clean and
simple". A new computer is three steps (docs\axKit\development-environment.md section 4):

  1. the programs, by winget, and the sign-in to GitHub (gh auth login): the maintainer's own steps, which this
     script names and never takes;
  2. git clone of the code, then this script: it clones the repositories beside the code, sets the git hooks and the
     git identity (GitHub's no-reply address for the signed-in account), copies NVDA's capture add-on, makes the
     folders of the working notes and of the run outputs, and puts the assistant's memory back from its copy;
  3. what only the maintainer does afterwards, named in the last lines: the two keys put back from their backups,
     Claude Code's sign-in, axKit Tools turned on.

-Check changes nothing. tools\session-start.ps1 runs it at every session, so that a computer set up by half says so
at once and not at the first release. The checks, in order:

  scripts       Windows PowerShell runs the repository's scripts: the policy of this user is set to RemoteSigned when
                it refuses them (a new Windows does), unless the computer's administrator set one
  programs      git, the .NET SDK that global.json names, gh, NVDA, KeePassXC's command line tool, Claude Code; the
                winget line for the missing ones is put on the clipboard
  github        gh is signed in
  identity      git's user.name is set and user.email is GitHub's no-reply address (rule 6: never a personal one)
  hooks         core.hooksPath is tools/hooks (rules 7 and 9)
  repositories  the management lists, the reports clone and the keys repository are beside the code
  add-on        NVDA's capture add-on is installed and is the repository's
  folders       the working notes' folder beside the lists and the run outputs' folder under %TEMP%
  memory        the assistant's memory is on this computer, put back from its copy in the management repository's
                folder .memory when there is none (tools\work-folders.ps1; a memory that is there is never written
                over)
  keys          the release key and the reports key are on this computer; without them the line says so and counts
                as nothing to do, since only a release and the reading of reports need them

This script never installs a program, never signs in and never reads the keys repository: it only looks whether the
folder is there and clones it when it is not. It never reads or copies the maintainer's local settings of Claude Code
(.claude\settings.local.json, what he allowed the assistant on one computer): they stay on their computer. Exit code
0 when nothing is left to do, 1 otherwise. It stays ASCII.

.EXAMPLE
  .\tools\new-computer.ps1 -Check   what is missing, nothing changed
  .\tools\new-computer.ps1          set up what the script can, and name the rest
  powershell -ExecutionPolicy Bypass -File .\tools\new-computer.ps1   the first run on a new Windows

.ROLE
  Group: session
  For: coordinator, scripts
  Example: .\tools\new-computer.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check)

$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'siblings.ps1')
. (Join-Path $PSScriptRoot 'work-folders.ps1')
$script:left = New-Object System.Collections.Generic.List[string]

function Write-Step([string]$Name, [bool]$Ok, [string]$Said, [string]$ToDo) {
    if ($Ok) { Write-Host "${Name}: ${Said}: ok"; return }
    Write-Host "${Name}: $ToDo"
    $script:left.Add($Name)
}

function Test-Program([string]$Program, [string[]]$Places) {
    if (Get-Command $Program -ErrorAction SilentlyContinue) { return $true }
    foreach ($place in $Places) { if ($place -and (Test-Path -LiteralPath $place)) { return $true } }
    return $false
}

# ---- scripts: Windows PowerShell must be allowed to run the repository's scripts ----
# A new Windows refuses every script (its policy is Restricted until one is set), so the first run of this script is
# started with -ExecutionPolicy Bypass (docs\axKit\development-environment.md section 4), and it sets the policy of
# this user to RemoteSigned, the one the development computer has: a script of this computer runs, one downloaded
# does not unless it is signed. The policy of this process (Bypass on that first run) is passed over, since it ends
# with the process; a policy set for the whole computer by its administrator is left as it is and named.
function Get-StandingPolicy {
    foreach ($scope in 'MachinePolicy', 'UserPolicy', 'CurrentUser', 'LocalMachine') {
        $policy = "$(Get-ExecutionPolicy -Scope $scope)"
        if ($policy -ne 'Undefined') { return @{ Scope = $scope; Policy = $policy } }
    }
    return @{ Scope = 'none'; Policy = 'Restricted' }
}
$standing = Get-StandingPolicy
$runs = $standing.Policy -in @('RemoteSigned', 'Unrestricted', 'Bypass')
if (-not $runs -and -not $Check -and $standing.Scope -notin @('MachinePolicy', 'UserPolicy')) {
    try { Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy RemoteSigned -Force -ErrorAction Stop } catch { }
    $standing = Get-StandingPolicy
    $runs = $standing.Policy -in @('RemoteSigned', 'Unrestricted', 'Bypass')
}
Write-Step 'scripts' $runs "Windows PowerShell runs this computer's scripts (the policy $($standing.Policy))" "Windows PowerShell refuses scripts (the policy $($standing.Policy), set at $($standing.Scope)): run powershell -ExecutionPolicy Bypass -File tools\new-computer.ps1, which sets this user's policy to RemoteSigned; a policy the computer's administrator set is his to change"

# ---- programs: named, never installed here ----
$programs = @(
    @{ Name = 'Git'; Id = 'Git.Git'; Found = (Test-Program 'git' @()) }
    @{ Name = 'the .NET SDK'; Id = 'Microsoft.DotNet.SDK.10'; Found = (Test-Program 'dotnet' @()) }
    @{ Name = 'GitHub CLI'; Id = 'GitHub.cli'; Found = (Test-Program 'gh' @()) }
    @{ Name = 'NVDA'; Id = 'NVAccess.NVDA'; Found = (Test-Program 'nvda' @((Join-Path ${env:ProgramFiles(x86)} 'NVDA\nvda.exe'), (Join-Path $env:ProgramFiles 'NVDA\nvda.exe'))) }
    @{ Name = 'KeePassXC'; Id = 'KeePassXCTeam.KeePassXC'; Found = (Test-Program 'keepassxc-cli' @((Join-Path $env:ProgramFiles 'KeePassXC\keepassxc-cli.exe'))) }
)
$missing = @($programs | Where-Object { -not $_.Found })
$install = @($missing | ForEach-Object { "winget install --id $($_.Id) --source winget" }) -join '; '
$onClipboard = ''
if ($missing.Count -gt 0 -and -not $Check) {
    # The line he runs is put on the clipboard, so that no program's id is typed by hand.
    try { Set-Clipboard -Value $install -ErrorAction Stop; $onClipboard = ' (the line is on the clipboard)' } catch { $onClipboard = '' }
}
Write-Step 'programs' ($missing.Count -eq 0) 'Git, the .NET SDK, GitHub CLI, NVDA and KeePassXC are installed' "missing: $(@($missing | ForEach-Object { $_.Name }) -join ', '): the maintainer runs: $install$onClipboard; then a new shell"

$claude = Test-Program 'claude' @((Join-Path $env:USERPROFILE '.local\bin\claude.exe'), (Join-Path $env:APPDATA 'npm\claude.cmd'))
Write-Step 'claude code' $claude 'installed' 'missing: the maintainer runs Anthropic''s installer (docs\axKit\development-environment.md section 1), then signs in'

$hasGit = [bool]($programs[0].Found)
$hasGh = [bool]($programs[2].Found)

# The SDK that global.json names: dotnet answers with an error in the repository's folder when it is not installed.
if ($programs[1].Found) {
    Push-Location $root
    # Every line is taken before the exit code is read: a pipeline cut short would end dotnet and lose its code.
    $said = @(& dotnet --version 2>$null)
    $sdkFound = ($LASTEXITCODE -eq 0)
    $sdk = "$($said | Select-Object -First 1)".Trim()
    Pop-Location
    Write-Step 'sdk' $sdkFound "the .NET SDK $sdk fits global.json" 'the installed .NET SDK does not fit global.json: the maintainer runs: winget upgrade --id Microsoft.DotNet.SDK.10 --source winget'
}

# ---- github: the sign-in is the maintainer's ----
$signedIn = $false
if ($hasGh) {
    & gh auth status 2>&1 | Out-Null
    $signedIn = ($LASTEXITCODE -eq 0)
    Write-Step 'github' $signedIn 'gh is signed in' 'gh is not signed in: the maintainer runs: gh auth login'
}

if ($hasGit) {
    # ---- identity ----
    $name = "$(& git -C $root config --get user.name)".Trim()
    $mail = "$(& git -C $root config --get user.email)".Trim()
    $fits = ($name -ne '') -and ($mail -match '@users\.noreply\.github\.com$')
    if (-not $fits -and -not $Check -and $signedIn) {
        # GitHub's no-reply address of the account: its number, a plus sign, its name, then the no-reply host. Put
        # together from its parts, so that no line of this file has the shape of an address (PrivacyTests).
        $number = "$(& gh api user --jq .id 2>$null | Select-Object -First 1)".Trim()
        $login = "$(& gh api user --jq .login 2>$null | Select-Object -First 1)".Trim()
        $shown = "$(& gh api user --jq .name 2>$null | Select-Object -First 1)".Trim()
        if (-not $shown -or $shown -eq 'null') { $shown = $login }
        $account = $number + '+' + $login + '@' + 'users.noreply.github.com'
        if ($account -match '^\d+\+[^@\s]+@users\.noreply\.github\.com$' -and $shown) {
            & git -C $root config user.email $account
            if ($name -eq '') { & git -C $root config user.name $shown }
            $fits = $true
        }
    }
    Write-Step 'identity' $fits 'git commits under a name and GitHub''s no-reply address' 'git''s user.name or user.email is not set to GitHub''s no-reply address: sign gh in and run tools\new-computer.ps1'

    # ---- hooks ----
    $hooks = Test-HooksInstalled $root
    if (-not $hooks -and -not $Check) {
        & git -C $root config core.hooksPath tools/hooks
        $hooks = Test-HooksInstalled $root
    }
    Write-Step 'hooks' $hooks 'the git hooks are installed' 'the git hooks are not installed: run tools\new-computer.ps1'

    # ---- the repositories beside the code ----
    $beside = @(
        @{ Folder = 'axkit-management'; Repository = 'KyleKeane/axkit-management' }
        @{ Folder = 'axkit-reports'; Repository = 'KyleKeane/AxKit-reports' }
        @{ Folder = 'axkit-keys'; Repository = 'KyleKeane/AxKit-keys' }
    )
    $absent = New-Object System.Collections.Generic.List[string]
    foreach ($entry in $beside) {
        $folder = Get-BesideFolder $entry.Folder
        if (Test-Path -LiteralPath (Join-Path $folder '.git')) { continue }
        if (-not $Check -and $signedIn) {
            & gh repo clone $entry.Repository $folder 2>&1 | Out-Null
            if ($LASTEXITCODE -eq 0) { continue }
        }
        $absent.Add($entry.Folder)
    }
    Write-Step 'repositories' ($absent.Count -eq 0) 'the lists, the reports clone and the keys repository are beside the code' "not beside the code: $($absent -join ', '): sign gh in and run tools\new-computer.ps1"
}

# ---- NVDA's capture add-on ----
$addOn = Join-Path $env:APPDATA 'nvda\addons\axkitCapture'
$ours = Join-Path $root 'tools\nvda-capture'
$plugin = 'globalPlugins\axkitCapture.py'
function Test-AddOn {
    if (-not (Test-Path -LiteralPath (Join-Path $addOn $plugin))) { return $false }
    return -not (Compare-Object @(Get-Content -LiteralPath (Join-Path $addOn $plugin)) @(Get-Content -LiteralPath (Join-Path $ours $plugin)))
}
$addOnFits = Test-AddOn
$copied = $false
if (-not $addOnFits -and -not $Check -and (Test-Path -LiteralPath (Join-Path $env:APPDATA 'nvda'))) {
    New-Item -ItemType Directory -Force -Path $addOn | Out-Null
    Copy-Item -Path (Join-Path $ours '*') -Destination $addOn -Recurse -Force
    $addOnFits = Test-AddOn
    $copied = $addOnFits
}
$addOnSaid = if ($copied) { 'NVDA''s capture add-on is copied: restart NVDA' } else { 'NVDA''s capture add-on is installed and is the repository''s' }
Write-Step 'add-on' $addOnFits $addOnSaid 'NVDA''s capture add-on is missing or differs from tools\nvda-capture: start NVDA once, then run tools\new-computer.ps1 and restart NVDA'

# ---- the folders of the work ----
$notes = Get-NotesFolder
$outputs = Get-OutputsFolder
if (-not $Check) {
    if ($notes -and (Test-Path -LiteralPath (Split-Path -Parent $notes)) -and -not (Test-Path -LiteralPath $notes)) { New-Item -ItemType Directory -Force -Path $notes | Out-Null }
    if (-not (Test-Path -LiteralPath $outputs)) { New-Item -ItemType Directory -Force -Path $outputs | Out-Null }
}
$foldersThere = (Test-Path -LiteralPath $notes) -and (Test-Path -LiteralPath $outputs)
Write-Step 'folders' $foldersThere 'the working notes'' folder and the run outputs'' folder are there' 'the working notes'' folder beside the lists or the run outputs'' folder is missing: run tools\new-computer.ps1'

# ---- the assistant's memory: put back from its copy beside the lists, never written over ----
$memoryThere = Test-Path -LiteralPath (Join-Path (Get-MemoryFolder) 'MEMORY.md')
$copyThere = Test-Path -LiteralPath (Join-Path (Get-MemoryCopyFolder) 'MEMORY.md')
$memorySaid = 'the assistant''s memory is on this computer'
if (-not $memoryThere -and $copyThere -and -not $Check) {
    [void](Restore-Memory)
    $memoryThere = Test-Path -LiteralPath (Join-Path (Get-MemoryFolder) 'MEMORY.md')
    $memorySaid = 'the assistant''s memory is put back from its copy beside the lists'
}
if (-not $memoryThere -and -not $copyThere) { $memorySaid = 'no memory of the assistant is kept yet, and none is owed' }
Write-Step 'memory' ($memoryThere -or -not $copyThere) $memorySaid 'the assistant''s memory is not on this computer and its copy is beside the lists: run tools\new-computer.ps1'

# ---- the keys: looked for, never read ----
$keyFolder = Join-Path $env:LOCALAPPDATA 'AxKit-release'
$keysThere = (Test-Path -LiteralPath (Join-Path $keyFolder 'release-key.bin')) -and (Test-Path -LiteralPath (Join-Path $keyFolder 'reports-key.bin'))
if ($keysThere) { Write-Host 'keys: the release key and the reports key are on this computer: ok' }
else { Write-Host 'keys: not on this computer: a release and the reading of reports need them; the maintainer puts them back with the two lines of docs\axKit\development-environment.md section 2: passed over.' }

if ($script:left.Count -eq 0) {
    Write-Host 'computer: set up for development: ok'
    if (-not $Check) { Write-Host 'Next, once on a new computer: .\test.ps1 (every test passes), .\manual_tests\prepare.ps1 (the files of the passes with NVDA), Claude Code''s sign-in, and axKit Tools turned on from a window''s axKit menu.' }
    exit 0
}
Write-Host "computer: $($script:left.Count) thing(s) left to set up: $($script:left -join ', ')"
exit 1
