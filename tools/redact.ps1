<#
.SYNOPSIS
  A filter for what a command prints, before it reaches a session: the profile folder, the account's name, e-mail
  addresses, GitHub tokens and private keys replaced (root CLAUDE.md rule 6).

.DESCRIPTION
  The pitfall this script removes: a log, a run's output or a page's text printed into the session can hold the
  account path (C:\Users\<name>\...) or an e-mail address, and each command would otherwise have to replace them by
  hand, which is easily forgotten. Pipe the output through it: every line comes out with
  the profile folder as %USERPROFILE%, the account name as <user> (whole words only), an e-mail address as
  <email>, a GitHub token as <token> and a private key as <private key>: its first line from the key's start, and
  every line after it to the key's end, since the key's body follows its first line. The token's and the key's
  patterns are the privacy scan's (tests\AxKit.Tests\PrivacyTests.cs, GitHubToken and PrivateKey, which
  tools\privacy-scan.ps1 reads), copied here because this script is also run from a folder without the tests
  (ToFileScriptTests holds that the two agree). It reads its input as text lines and writes text lines. The script
  stays ASCII.

.EXAMPLE
  Get-Content $log | .\tools\redact.ps1
  dotnet run --project tools/AxAutomate -c Release --no-build -- tests\scripts\axTask 2>&1 | .\tools\redact.ps1

.ROLE
  Group: helper
  For: coordinator, scripts
  Example: Get-Content $env:TEMP\axkit-work\run.txt | .\tools\redact.ps1
#>
[CmdletBinding()]
param([Parameter(ValueFromPipeline = $true)][AllowEmptyString()][object]$Line)

begin {
    $profileFolder = [regex]::Escape($env:USERPROFILE)
    $account = if ($env:USERNAME) { '\b' + [regex]::Escape($env:USERNAME) + '\b' } else { $null }
    $mail = '[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}'
    # The privacy scan's two patterns, copied from tests\AxKit.Tests\PrivacyTests.cs (GitHubToken, PrivateKey) as
    # written there; ToFileScriptTests fails when the two differ.
    $token = '\b(ghp|gho|ghu|ghs|ghr)_[A-Za-z0-9]{20,}|\bgithub_pat_[A-Za-z0-9_]{20,}'
    $keyStart = '-----BEGIN [A-Z ]*PRIVATE KEY-----'
    $keyEnd = '-----END [A-Z ]*PRIVATE KEY-----'
    # Whether the lines read are inside a key, after its first line and before its end.
    $inKey = $false
}

process {
    $text = "$Line"
    if ($inKey) {
        if ($text -cmatch $keyEnd) { $inKey = $false }
        '<private key>'
        return
    }
    if ($text -cmatch $keyStart) {
        # From the key's start to its end on the same line, or to the line's end, and the next lines with it.
        $inKey = -not ($text -cmatch ($keyStart + '.*?' + $keyEnd))
        $text = [regex]::Replace($text, $keyStart + '(.*?' + $keyEnd + '|.*$)', '<private key>')
    }
    $text = [regex]::Replace($text, $token, '<token>')
    $text = [regex]::Replace($text, $profileFolder, '%USERPROFILE%', 'IgnoreCase')
    # The profile folder with forward slashes, as git and some tools print it.
    $text = [regex]::Replace($text, [regex]::Escape($env:USERPROFILE.Replace('\', '/')), '%USERPROFILE%', 'IgnoreCase')
    $text = [regex]::Replace($text, $mail, '<email>')
    if ($account) { $text = [regex]::Replace($text, $account, '<user>', 'IgnoreCase') }
    $text
}
