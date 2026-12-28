<#
.SYNOPSIS
  Push main and wait for GitHub's build of exactly the commit that was pushed.

.DESCRIPTION
  The pitfalls this script removes (docs/axKit/working-process.md section 10; the session of 2026-12-01):
  - a wait matched an earlier commit's subject and never ended, since GitHub builds only the head of a push;
  - a wait on the short commit id never ended, since gh run list --commit matches only the full id;
  - a push started with a plain & in the shell could end with the shell, and the wait then waited for nothing;
  - a commit made while the push ran became the head the wait did not know.
  Here the full id of HEAD is read once, before the push; the push sends exactly that commit (git push origin
  <id>:refs/heads/main) and goes through tools\native.ps1, so that the pre-push hook runs the push check; the wait
  asks gh for that id alone, once a minute, up to -Minutes. Run the script as one tracked background task and commit
  nothing until it ends. The push's output goes to a log in the temporary folder (or -LogFile); the push check's lines
  of the open items the push worked on and the last lines of it are printed, then one line:
    "Build of <id>: success <title>" (exit 0), "Build of <id>: failure <title>" or a refused push (exit 1),
    "No build of <id> after <n> minutes" (exit 2; a gh call that fails is tried again a minute later, until then).
  A build that completed is also kept as one JSON line {"time","sha","conclusion"} in %TEMP%\axkit-work\pushes.jsonl,
  the record of builds that tools\health.ps1 reads.
  The script stays ASCII.

.EXAMPLE
  .\tools\push-and-watch.ps1
  .\tools\push-and-watch.ps1 -Minutes 60

.ROLE
  Group: coordinator
  For: coordinator
  Why: the push of main and the wait for GitHub's build, once a chain is committed
  Example: .\tools\push-and-watch.ps1 -Minutes 60
#>
[CmdletBinding()]
param(
    [int]$Minutes = 40,
    [string]$LogFile = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $root

$sha = (& git rev-parse HEAD).Trim()
$short = $sha.Substring(0, 8)
$pushLog = $LogFile
if (-not $pushLog) { $pushLog = Join-Path $env:TEMP "axkit-push-$short.log" }
$errLog = "$pushLog.err"

# Outside call, program, git: the push of main to GitHub, through tools\native.ps1 and its pre-push hook.
$push = Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File',
    (Join-Path $root 'tools\native.ps1'), 'git', 'push', 'origin', "${sha}:refs/heads/main") -NoNewWindow -Wait -PassThru `
    -RedirectStandardOutput $pushLog -RedirectStandardError $errLog
$pushed = $push.ExitCode
$lines = @(Get-Content -LiteralPath $pushLog) + @(Get-Content -LiteralPath $errLog)
# The push check's lines of the open items the push worked on (tools\push-check.ps1), wherever they stand in the log,
# so that the one who pushed reads them; then the last lines.
$lines | Where-Object { "$_" -like 'Push check: worked on, still open:*' } | ForEach-Object { Write-Host $_ }
$lines | Select-Object -Last 4 | ForEach-Object { Write-Host $_ }
if ($pushed -ne 0) {
    Write-Host "Push of $short refused (exit $pushed): nothing to wait for. The log: $pushLog"
    exit 1
}

$repo = ''
$deadline = (Get-Date).AddMinutes($Minutes)
while ((Get-Date) -lt $deadline) {
    if (-not $repo) {
        # Outside call, program, gh: the repository's name and its build of this commit on GitHub.
        $name = & gh repo view --json nameWithOwner -q .nameWithOwner
        if ($LASTEXITCODE -ne 0 -or -not $name) {
            Write-Host "gh did not answer (exit $LASTEXITCODE): trying again in a minute."
            Start-Sleep -Seconds 60
            continue
        }
        $repo = "$name".Trim()
    }
    # Outside call, program, gh: the build of exactly this commit, by its full id.
    $answer = & gh run list --repo $repo --workflow build.yml --commit $sha --limit 1 --json status,conclusion,displayTitle
    if ($LASTEXITCODE -ne 0) {
        Write-Host "gh did not answer (exit $LASTEXITCODE): trying again in a minute."
        Start-Sleep -Seconds 60
        continue
    }
    # Assigned first: Windows PowerShell 5.1's ConvertFrom-Json gives a JSON array to the pipe as one object.
    $runs = $answer | ConvertFrom-Json
    $run = @($runs) | Select-Object -First 1
    if ($run -and $run.status -eq 'completed') {
        Write-Host "Build of ${short}: $($run.conclusion) $($run.displayTitle)"
        # The record of builds, one JSON line a push, for tools\health.ps1's red builds per push; nothing here may
        # change the answer.
        try {
            $line = [ordered]@{ time = (Get-Date).ToUniversalTime().ToString('o'); sha = $sha; conclusion = "$($run.conclusion)" } | ConvertTo-Json -Compress
            [IO.File]::AppendAllText((Join-Path $env:TEMP 'axkit-work\pushes.jsonl'), $line + "`n", (New-Object Text.UTF8Encoding($false)))
        } catch { }
        if ($run.conclusion -eq 'success') { exit 0 }
        exit 1
    }
    Start-Sleep -Seconds 60
}
Write-Host "No build of $short after $Minutes minutes."
exit 2
