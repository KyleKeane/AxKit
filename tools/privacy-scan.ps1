<#
.SYNOPSIS
  Reads every commit of a push, its message and every line it adds, for what must never leave the computer: an
  e-mail address, a path into a Windows account, a GitHub token, a private key (root CLAUDE.md rule 6).

.DESCRIPTION
  The push check (tools\push-check.ps1) runs it before anything is pushed. GitHub's build runs PrivacyTests over the
  files as well, but GitHub's build is after the push, and for this one rule that is too late: the repository is
  public. The tests read the files as they are; this script reads the commits, so that an address added by one
  commit and taken out by the next, which the files no longer show and the history still holds, is found too.

  The four patterns are not written here. They are read from the two source files that hold them, the regular
  expressions of AxKit.Core\Redaction.cs (EmailRegex, UserPathRegex) and of tests\AxKit.Tests\PrivacyTests.cs
  (GitHubToken, PrivateKey), so that the tests and this script can never come to disagree; a pattern that is not
  found where it is expected ends the script with 1, and the push is refused.

  What is read: the commits of -Range (by default what the remote's main does not have, origin/main..HEAD; with no
  remote main, every commit of HEAD), each commit's message but for the lines git and GitHub write with an address
  of their own (Co-Authored-By, Signed-off-by), and every line a commit adds to a text file. A finding is named by
  its commit, its file and its kind, never by its text, which would put it into the output. Exit code 0 when
  nothing was found, 1 otherwise. The script stays ASCII (Windows PowerShell 5.1 reads it as ANSI).

.EXAMPLE
  .\tools\privacy-scan.ps1
  .\tools\privacy-scan.ps1 -Range HEAD~3..HEAD

.ROLE
  Group: check
  For: coordinator, scripts
  Example: .\tools\privacy-scan.ps1 -Range HEAD~3..HEAD
#>
[CmdletBinding()]
param(
    [string]$Range = '',
    # The repository read: this script's own by default (a test hands its own).
    [string]$Repository = ''
)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$sources = Split-Path -Parent $here
if ($Repository -eq '') { $Repository = $sources }

# The pattern of one regular expression of a source file: the verbatim string of the GeneratedRegex attribute on the
# line above the method's declaration, with its doubled quotes made single.
function Get-SourcePattern([string]$File, [string]$Method) {
    $lines = [IO.File]::ReadAllLines((Join-Path $sources $File))
    for ($i = 1; $i -lt $lines.Length; $i++) {
        if ($lines[$i] -match ('\bRegex\s+' + [regex]::Escape($Method) + '\(\)') -and $lines[$i - 1] -match '\[GeneratedRegex\(@"((?:[^"]|"")*)"') {
            return $Matches[1].Replace('""', '"')
        }
    }

    throw "Privacy scan: the pattern $Method was not found in $File, so nothing can be checked."
}

try {
    $kinds = @(
        [pscustomobject]@{ Name = 'an e-mail address'; Regex = [regex](Get-SourcePattern 'src\AxKit.Core\Redaction.cs' 'EmailRegex') },
        [pscustomobject]@{ Name = 'a path into a Windows account'; Regex = [regex](Get-SourcePattern 'src\AxKit.Core\Redaction.cs' 'UserPathRegex') },
        [pscustomobject]@{ Name = 'a GitHub token'; Regex = [regex](Get-SourcePattern 'tests\AxKit.Tests\PrivacyTests.cs' 'GitHubToken') },
        [pscustomobject]@{ Name = 'a private key'; Regex = [regex](Get-SourcePattern 'tests\AxKit.Tests\PrivacyTests.cs' 'PrivateKey') }
    )
} catch {
    Write-Host $_.Exception.Message
    exit 1
}

if ($Range -eq '') {
    # Outside call, program, git: whether the remote's main is known here.
    & git -C $Repository rev-parse --verify -q origin/main 2>&1 | Out-Null
    $Range = if ($LASTEXITCODE -eq 0) { 'origin/main..HEAD' } else { 'HEAD' }
}

# One record per commit, begun by a line of its own that holds a mark and the commit's short name; then its message,
# then the changes it makes, as git prints them. A line of the message that happened to begin with the mark would
# only begin a record early, and its lines would still be read.
$mark = 'axkit-privacy-scan-commit '
# Outside call, program, git: the commits of the range, each with its message and the lines it adds.
$log = @(& git -C $Repository log --no-color --no-ext-diff -p "--format=$mark%h%n%B" $Range 2>$null)
if ($LASTEXITCODE -ne 0) {
    Write-Host "Privacy scan: git could not list the commits of $Range, so nothing was checked."
    exit 1
}

$found = New-Object System.Collections.Generic.List[string]
$commit = ''
$file = ''
$inChanges = $false
$commits = 0
foreach ($entry in $log) {
    $line = "$entry"
    if ($line.StartsWith($mark)) {
        $commit = $line.Substring($mark.Length).Trim()
        $file = 'its message'
        $inChanges = $false
        $commits++
        continue
    }

    if ($line.StartsWith('diff --git ')) { $inChanges = $true; $file = ''; continue }
    if ($inChanges) {
        if ($line.StartsWith('+++ ')) { $file = $line.Substring(4) -replace '^b/', ''; continue }
        # Only what the commit adds; a line it takes out was pushed by an earlier commit or never.
        if (-not $line.StartsWith('+')) { continue }
        $text = $line.Substring(1)
    } else {
        # The lines git and GitHub write into a message with an address of their own.
        if ($line -match '^\s*(Co-Authored-By|Signed-off-by):') { continue }
        $text = $line
    }

    foreach ($kind in $kinds) {
        if ($kind.Regex.IsMatch($text)) {
            $where = "$commit ${file}: $($kind.Name)"
            if (-not $found.Contains($where)) { $found.Add($where) }
        }
    }
}

if ($found.Count -gt 0) {
    Write-Host "Privacy scan: $($found.Count) place(s) in the commits of $Range hold what must not leave the computer (CLAUDE.md rule 6):"
    $found | ForEach-Object { Write-Host "  $_" }
    Write-Host 'Take it out of the commit itself (git commit --amend for the newest, a rebase for an older one): a later commit that removes it leaves it in the history. A token or a key that was written down is revoked as well.'
    exit 1
}

Write-Host "Privacy scan: $commits commit(s) of $Range read, nothing found."
exit 0
