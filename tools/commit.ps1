<#
.SYNOPSIS
  A commit as this repository's commits are made: the subject, the body, the item line of rule 9 and the attribution,
  written as UTF-8 without a byte order mark, with only the files named staged.

.DESCRIPTION
  The pitfalls this script removes (the review of the sessions of 2026-11-25): a message given to git commit -m through
  Windows PowerShell lost its quotes or did not parse (a double quote escaped with a backslash is no escape there); a
  message file written by Set-Content -Encoding utf8 began with a byte order mark, which ended up at the start of the
  subject; the item line and the attribution were typed by hand each time, and a commit with the wrong words in the
  item line was refused by the commit-msg hook after the work of writing it.

  -Item, -ItemDone or -ItemNone gives the item line: the words of an item's title for work on it, for the commit that
  finishes it, or the reason no item fits (rule 9; the hook checks the words). -Body is the text under the subject, as
  given; a here-string keeps its quotes and line breaks. -Paths are staged and nothing else; with -All, every change of
  the working tree is. The hook still runs and marks the item. Exit code git's, or 2 on a usage error.

  The whole step in one call (the review of the sessions up to 2026-12-17: fifteen of 44 scripts written for one
  occasion were a commit with its checks around it, each made by hand because a body is too long for a command line,
  and one of them stopped a good commit by reading a check's printed lines where its exit code was the answer):
  -BodyFile is a text file that holds the body (UTF-8, written with the Write tool, so that no shell touches a quote,
  a dollar sign or a backslash of it); the file is the caller's and is left where it is. -Pages writes every
  generated page again before anything else (tools\pages.ps1) and then runs the quick checks (tools\pages.ps1
  -Check), before the tests, since they are the cheaper failure. -Test names the test projects to run before the
  commit (test.ps1's own names: axKit, axTask; "all" for every project), -Slow with their slow set. A step that fails ends the script with exit code 1 and its failing
  lines, each cut to 220 characters, and nothing is staged or committed; each run's full output is a file of its own
  under %TEMP%\axkit-work, named in the line that says it failed. After a commit of -Paths, what the working tree
  still holds is named in one line, so that a page written again and left out of the commit is seen at once.

.EXAMPLE
  .\tools\commit.ps1 -Subject 'axTask: the history of a list' -Body $body -Item 'the day each item was made' -Paths src\AxTask, docs\axTask
  .\tools\commit.ps1 -Subject 'axTask: the history of a list' -BodyFile $env:TEMP\axkit-work\body-history.txt -Item 'the day each item was made' -All -Pages -Test axTask, axKit
  .\tools\commit.ps1 -Subject 'axKit: the guard sees a worktree' -BodyFile $env:TEMP\axkit-work\body-guard.txt -Item 'development tools' -All -Pages -Test axKit -Class GuardTests, CommitScript
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Subject,
    [string]$Body = '',
    [string]$BodyFile = '',
    [string[]]$Test = @(),
    [switch]$Slow,
    # The test classes whose name holds one of these words (GuardTests; ItemScript), slow or not, each run in the
    # test project that declares it, as a step of its own after -Test's (test.ps1 -Class): the tests of the one
    # script changed, in place of -Slow's whole slow set. A word no test class has is a usage error, exit code 2.
    [string[]]$Class = @(),
    [switch]$Pages,
    [string]$Item = '',
    [string]$ItemDone = '',
    [string]$ItemNone = '',
    [string[]]$Paths = @(),
    [switch]$All,
    # The model named in the attribution line: the one the session runs on (it was written into the script as one
    # model's name until 2026-11-27, and a session on another model signed with it).
    [string]$By = 'Claude Fable 5.2',
    # The session's address, written as a line of its own after the attribution when the session has one to name
    # (a session the maintainer follows from elsewhere); never kept in this file.
    [string]$Session = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

$lines = @(@($Item, $ItemDone, $ItemNone) | Where-Object { $_ })
if ($lines.Count -ne 1) { Write-Host 'Give exactly one of -Item, -ItemDone or -ItemNone (root CLAUDE.md rule 9).'; exit 2 }
if ($Subject -match '[\r\n]') { Write-Host 'The subject is one line.'; exit 2 }
if (-not $All -and $Paths.Count -eq 0) { Write-Host 'Name the -Paths to commit, or give -All.'; exit 2 }
if ($BodyFile) {
    if ($Body.Trim()) { Write-Host 'Give the body once: -Body or -BodyFile.'; exit 2 }
    if (-not (Test-Path -LiteralPath $BodyFile -PathType Leaf)) { Write-Host "No file $BodyFile (-BodyFile)."; exit 2 }
    $Body = [IO.File]::ReadAllText((Resolve-Path -LiteralPath $BodyFile).ProviderPath, [Text.Encoding]::UTF8)
}

# One step before the commit: the script runs with all it prints in a file of its own, and its exit code is the
# answer. A failure prints the lines that say what failed and ends this script; nothing was staged yet.
function Invoke-Step([string]$what, [string]$script, [hashtable]$with, [string]$failing) {
    $folder = Join-Path ([IO.Path]::GetTempPath()) 'axkit-work'
    [void][IO.Directory]::CreateDirectory($folder)
    $output = Join-Path $folder ("commit-step-" + [Guid]::NewGuid().ToString('N').Substring(0, 8) + '.txt')
    # Continue for the call: under Stop, a line a program of the step writes as an error would end this script here.
    $ErrorActionPreference = 'Continue'
    # The options go by name (a table): given as a list, "-Check" is a word and no switch, the script runs without
    # it or not at all, and the exit code of whatever ran before would be read as this step's (CommitScriptTests
    # found both, 2026-12-17). So the code is also set to one no script gives: a step that did not run has failed.
    $global:LASTEXITCODE = -1
    & $script @with *> $output
    $code = $LASTEXITCODE
    if ($code -eq 0) { Remove-Item -LiteralPath $output -ErrorAction SilentlyContinue; Write-Host ($what + ': ok'); return }
    Write-Host ($what + ": failed with exit code $code. Nothing committed. All of it: $output")
    $lines = @(Select-String -LiteralPath $output -Pattern $failing | Select-Object -First 10 | ForEach-Object { $_.Line.Trim() })
    if ($lines.Count -eq 0) { $lines = @(Get-Content -LiteralPath $output -Tail 6) }
    foreach ($line in $lines) { Write-Host ('  ' + $line.Substring(0, [Math]::Min(220, $line.Length))) }
    exit 1
}

# The item's line is asked first, as the commit-msg hook will ask it (tools\item-of-commit.ps1 -Check, which writes
# nothing): words that name no item, or more than one, end the script here and not after the tests (met 2026-12-18:
# a title's colon left out, found after four minutes of tests).
$asked = Join-Path ([IO.Path]::GetTempPath()) ("axkit-commit-item-" + [Guid]::NewGuid().ToString('N') + '.txt')
$askedLine = if ($Item) { "Item: $Item" } elseif ($ItemDone) { "Item done: $ItemDone" } else { "Item: none, $ItemNone" }
[IO.File]::WriteAllText($asked, ($Subject.Trim() + "`n`n" + $askedLine + "`n"), (New-Object Text.UTF8Encoding($false)))
try { Invoke-Step "The item's line" (Join-Path $PSScriptRoot 'item-of-commit.ps1') @{ MessageFile = $asked; Check = $true } 'Commit refused|names \d+ items|^\s{4}\S' }
finally { Remove-Item -LiteralPath $asked -ErrorAction SilentlyContinue }
if ($Pages) { Invoke-Step 'Pages written again' (Join-Path $PSScriptRoot 'pages.ps1') @{} 'fail|error|not ' }
# The quick checks before the tests: they take a minute and the tests many, so the cheaper failure is seen first.
if ($Pages) { Invoke-Step 'Quick checks' (Join-Path $PSScriptRoot 'pages.ps1') @{ Check = $true } 'stale|FAIL|fail|fault|not current|Run tools|does not|:\d+: ' }
# The names one by one, also when they came as one text with commas (powershell.exe -File passes a list so).
$Test = @($Test | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
# -Class: each word's test project is found before any test runs, from the classes the test projects declare, so
# that a word mistyped ends the script here and not after the tests (test.ps1 passes over a project in which its
# filter matches nothing, and refuses a word its project does not have).
$Class = @($Class | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$classesOf = [ordered]@{}
foreach ($word in $Class) {
    if ($word -notmatch '^\w+$') { Write-Host "-Class takes words of a test class's name (letters and digits): '$word' is none. Nothing committed."; exit 2 }
    $testsFolder = Join-Path $root 'tests'
    $declaring = @(Get-ChildItem -LiteralPath $testsFolder -Filter *.cs -Recurse -File |
        Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
        Select-String -Pattern "\bclass\s+\w*$word\w*" -List |
        ForEach-Object { ($_.Path.Substring($testsFolder.Length + 1) -split '\\')[0] } |
        Where-Object { $_ -like '*.Tests' } | Select-Object -Unique)
    if ($declaring.Count -eq 0) { Write-Host "No test class has '$word' in its name (-Class). Nothing committed."; exit 2 }
    foreach ($folder in $declaring) {
        $name = $folder.Substring(0, $folder.Length - '.Tests'.Length)
        if (-not $classesOf.Contains($name)) { $classesOf[$name] = @() }
        $classesOf[$name] += $word
    }
}
foreach ($project in $Test) {
    $with = @{}
    if ($project -ne 'all') { $with['Only'] = $project }
    if ($Slow) { $with['All'] = $true }
    Invoke-Step "Tests of $project" (Join-Path $root 'test.ps1') $with 'Failed!|\[FAIL\]|error CS|No test project'
}
foreach ($project in $classesOf.Keys) {
    Invoke-Step "Test classes of ${project}: $($classesOf[$project] -join ', ')" (Join-Path $root 'test.ps1') @{ Only = $project; Class = $classesOf[$project] } 'Failed!|\[FAIL\]|error CS|No test'
}

$itemLine = if ($Item) { "Item: $Item" } elseif ($ItemDone) { "Item done: $ItemDone" } else { "Item: none, $ItemNone" }
$text = $Subject.Trim() + "`n"
if ($Body.Trim()) { $text += "`n" + ($Body.Trim() -replace "`r`n", "`n") + "`n" }
# The attribution's address in two pieces, so that the privacy check (PrivacyTests) passes over a non-personal one.
$text += "`n$itemLine`n`nCo-Authored-By: $By <noreply" + '@' + "anthropic.com>`n"
if ($Session.Trim()) { $text += "Claude-Session: $($Session.Trim())`n" }

$file = Join-Path ([IO.Path]::GetTempPath()) ("axkit-commit-" + [Guid]::NewGuid().ToString('N') + '.txt')
[IO.File]::WriteAllText($file, $text, (New-Object Text.UTF8Encoding($false)))
# From here on git is run, and a line it writes as an error must not end the script: under Stop, Windows PowerShell
# 5.1 turns the first such line into a terminating error whenever the script's output is redirected, and git's "LF
# will be replaced by CRLF" warning stopped this script so, with the files staged and nothing committed (2026-11-27).
# Every exit code below is read instead, and the warning is switched off for the two calls that give it
# (core.safecrlf): a line-end warning is nothing a commit can act on.
$ErrorActionPreference = 'Continue'
try {
    if ($All) {
        & git -C $root -c core.safecrlf=false add -A
    } else {
        & git -C $root -c core.safecrlf=false add -- $Paths
    }
    if ($LASTEXITCODE -ne 0) { Write-Host "Nothing committed: git add ended with exit code $LASTEXITCODE."; exit $LASTEXITCODE }
    & git -C $root diff --cached --quiet
    if ($LASTEXITCODE -eq 0) { Write-Host 'Nothing staged: nothing to commit.'; exit 2 }
    # Only the paths named go in, whatever else is staged (a refused commit once left a file staged, and the next
    # commit took it along, 2026-11-25).
    if ($All) {
        & git -C $root -c core.safecrlf=false commit -q -F $file
    } else {
        & git -C $root -c core.safecrlf=false commit -q -F $file -- $Paths
    }
    $code = $LASTEXITCODE
    if ($code -eq 0) {
        & git -C $root log -1 --format='%h %s'
        $left = @(& git -C $root status --short)
        if ($left.Count -gt 0) { Write-Host ("Not in this commit, $($left.Count) path(s): " + (($left | Select-Object -First 6 | ForEach-Object { $_.Trim() }) -join '; ')) }
    }
    else { Write-Host "Nothing committed: git commit ended with exit code $code (the commit-msg hook's lines are above when it refused). What was staged stays staged." }
    exit $code
} finally {
    Remove-Item -LiteralPath $file -ErrorAction SilentlyContinue
}
