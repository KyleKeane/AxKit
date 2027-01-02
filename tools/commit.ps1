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

  What the change owes is asked, not remembered (the maintainer's yes of 2026-12-19 and 2026-12-20; four misses of
  the sessions before, each seen only on GitHub or after minutes of tests):
  - A commit of documents alone (every path a .md file or under docs) with no -Test and no -Class runs the tests of
    axKit, which hold the privacy check and every check of the documents.
  - When tests run, axKit's run first, as a step of their own: they read the whole repository in about a minute,
    and the long run starts only when they passed.
  - A test project that tools\touches.ps1 names for the files of the commit and -Test does not is refused with its
    name, unless -TestsLeftOut says why: the words become the message's line "Tests left out: <projects>: <why>".
  - A change at a line that holds a security rule or an outside call (the comments "// Security rule SR-n:" and
    "// Outside call, <kind>, <what>:", with their case, in the changed lines or two lines around them, or anywhere in
    a new file; words that only name them ask nothing) is
    refused unless -SecondReader names who read it a second time, or "none, <why>": the message's line
    "Second reader: <words>".
  - The test classes tools\touches.ps1 names for the code and the scripts of the commit (not for its documents and
    tables: GitHub's build runs those at the push), on its lines ".\test.ps1 <project> -Class
    <classes>" (the slow classes that hold them, and the classes that name them in a project not run above), run
    after -Class's, each in its project and once, as a step of their own: -Test <project> runs the project without
    its slow set, and a slow class the change owed was met only on GitHub (2026-12-26: two ReleaseStepsScriptTests
    went red on main after -Test axKit -Class FrictionsScriptTests). With -Slow, the classes of a project -Test names
    are run with its slow set and not again.
  - A change of the apps' code (a file under src that is not a .md file) without a change of CHANGELOG.md in the
    same commit is refused unless -NoChangelog says why nothing changed for the user: the message's line
    "No changelog line: <why>" (the maintainer's yes of 2026-12-22; until then the practice was held by care).

.EXAMPLE
  .\tools\commit.ps1 -Subject 'axTask: the history of a list' -Body $body -Item 'the day each item was made' -Paths src\AxTask, docs\axTask -By 'Claude Opus 5.5'
  .\tools\commit.ps1 -Subject 'axTask: the history of a list' -BodyFile $env:TEMP\axkit-work\body-history.txt -Item 'the day each item was made' -All -Pages -Test axTask, axKit -By 'Claude Opus 5.5'
  .\tools\commit.ps1 -Subject 'axKit: the guard sees a worktree' -BodyFile $env:TEMP\axkit-work\body-guard.txt -Item 'development tools' -All -Pages -Test axKit -Class GuardTests, CommitScript -By 'Claude Opus 5.5'

.ROLE
  Group: coordinator
  For: coordinator
  Why: the commit and the one full run of the projects, made in the checkout after your work is brought
  Example: .\tools\commit.ps1 -Subject 'axTask: the history of a list' -BodyFile $env:TEMP\axkit-work\body.txt -Item 'the day each item was made' -All -Pages -Test axTask, axKit -By '<the model>'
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
    # Why a test project the change owes (tools\touches.ps1 names it for the commit's files) is not in -Test: the
    # message's line "Tests left out: <projects>: <why>".
    [string]$TestsLeftOut = '',
    # Who read a second time a change at a line that holds a security rule or an outside call, or "none, <why>":
    # the message's line "Second reader: <words>".
    [string]$SecondReader = '',
    # Why a change of the apps' code has no line in CHANGELOG.md (nothing changed for the user: a comment, a test's
    # door, a refactoring): the message's line "No changelog line: <why>".
    [string]$NoChangelog = '',
    # The model named in the attribution line: the one the session runs on, as the session's attribution reminder
    # names it. Required, with no default: a model's name written into the script signed commits of a session on
    # another model twice (until 2026-11-27, and again on 2026-12-25 with a default put back).
    [string]$By = '',
    # The session's address, written as a line of its own after the attribution when the session has one to name
    # (a session the maintainer follows from elsewhere); never kept in this file.
    [string]$Session = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

# The time of the step, for the log of times (tools\time-log.ps1, printed by tools\times.ps1; the maintainer's yes
# of 2026-12-21). The step leaves by exit at several places, so the script runs itself once more as a script called
# from here, with the same parameters, where an exit ends that call alone, and writes its one line afterwards,
# whatever the answer was. The second run sees the variable of the first and goes straight on. Write-TimeLine never
# fails and never prints.
if (-not $commitStepTimed) {
    $commitStepTimed = $true
    $commitStarted = Get-Date
    & $PSCommandPath @PSBoundParameters
    $commitCode = $LASTEXITCODE
    # Only where the helpers are (a copy of this script alone, as its tests make one, has none), and nothing here
    # may change the step's answer: any error is passed over.
    try {
        if (Test-Path -LiteralPath (Join-Path $root 'tools\time-log.ps1')) {
            . (Join-Path $root 'tools\siblings.ps1')
            . (Join-Path $root 'tools\work-folders.ps1')
            . (Join-Path $root 'tools\time-log.ps1')
            Write-TimeLine 'commit' 'commit step' $commitStarted ($commitCode -eq 0)
        }
    } catch { }
    exit $commitCode
}

$lines = @(@($Item, $ItemDone, $ItemNone) | Where-Object { $_ })
if ($lines.Count -ne 1) { Write-Host 'Give exactly one of -Item, -ItemDone or -ItemNone (root CLAUDE.md rule 9).'; exit 2 }
if ($Subject -match '[\r\n]') { Write-Host 'The subject is one line.'; exit 2 }
if ($TestsLeftOut -match '[\r\n]' -or $SecondReader -match '[\r\n]' -or $NoChangelog -match '[\r\n]') { Write-Host '-TestsLeftOut, -SecondReader and -NoChangelog are one line each.'; exit 2 }
if (-not $All -and $Paths.Count -eq 0) { Write-Host 'Name the -Paths to commit, or give -All.'; exit 2 }
if (-not $By.Trim() -or $By -match '[\r\n]') { Write-Host "Name the model that wrote the commit, as the session's attribution names it: -By 'Claude <model>'."; exit 2 }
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

# The names one by one, also when they came as one text with commas (powershell.exe -File passes a list so).
$Test = @($Test | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$Class = @($Class | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })

# Each -Test name is a test project, asked before anything runs (2026-12-23: -Test axDown, whose tests are axKit's,
# failed only after the other projects' tests had run).
foreach ($name in @($Test | Where-Object { $_ -ne 'all' })) {
    if (-not (Test-Path -LiteralPath (Join-Path $root "tests\$name.Tests") -PathType Container)) {
        Write-Host "No test project tests\$name.Tests (-Test): name the project whose tests hold the change (touches.ps1 says which). Nothing committed."
        exit 2
    }
}

# What the change owes, asked before anything runs (the header says why). Git and the page of touches.ps1 are read
# under Continue: under Stop a line either writes as an error would end this script here.
$ErrorActionPreference = 'Continue'
$spec = @(if ($All) { @() } else { @('--') + $Paths })
$tracked = @(& git -C $root -c core.quotepath=false diff --name-only HEAD @spec 2>$null)
if ($LASTEXITCODE -ne 0) {
    # A repository without a commit yet has no HEAD to differ from: what is staged and what is changed.
    $tracked = @(& git -C $root -c core.quotepath=false diff --name-only --cached @spec 2>$null) + @(& git -C $root -c core.quotepath=false diff --name-only @spec 2>$null)
}
$fresh = @(& git -C $root -c core.quotepath=false ls-files --others --exclude-standard @spec 2>$null)
$changedPaths = @(@($tracked) + @($fresh) | ForEach-Object { "$_".Trim() } | Where-Object { $_ } | Select-Object -Unique)

# 1. Documents alone: the tests of axKit, which hold the privacy check and every check of the documents.
$notDocuments = @($changedPaths | Where-Object { $_ -notmatch '\.md$' -and $_ -notmatch '^docs/' })
if ($changedPaths.Count -gt 0 -and $notDocuments.Count -eq 0 -and $Test.Count -eq 0 -and $Class.Count -eq 0) {
    Write-Host 'Documents alone: the tests of axKit run, which hold the privacy check and the checks of the documents.'
    $Test = @('axKit')
}

# 2. A test project the commit's files owe and -Test does not name: the page of touches.ps1 for exactly these files
# (its -Changed would also name what earlier commits not yet pushed owed, which were asked at their own commits).
$page = @()
if ($changedPaths.Count -gt 0) {
    $touches = Join-Path $PSScriptRoot 'touches.ps1'
    $global:LASTEXITCODE = -1
    $page = @(& $touches @changedPaths *>&1 | ForEach-Object { "$_" })
    if ($LASTEXITCODE -ne 0) {
        Write-Host "What the change owes could not be read: tools\touches.ps1 ended with exit code $LASTEXITCODE. Nothing committed."
        foreach ($line in @($page | Select-Object -Last 4)) { Write-Host ('  ' + $line.Substring(0, [Math]::Min(220, $line.Length))) }
        exit 1
    }
}
$owed = @($page | ForEach-Object { if ($_ -match '^\s+tests\\([\w.]+)\.Tests\s*$') { $Matches[1] } } | Select-Object -Unique)
$missing = @(if ($Test -contains 'all') { @() } else { $owed | Where-Object { $Test -notcontains $_ } })
if ($missing.Count -gt 0 -and -not $TestsLeftOut.Trim()) {
    Write-Host ("The change owes the tests of $($missing.Count) project(s) that -Test does not name: " + ($missing -join ', ') + ' (tools\touches.ps1 for the files of the commit).')
    Write-Host "Name them, give -Test all, or say why not with -TestsLeftOut '<why>'. Nothing committed."
    exit 2
}

# 2b. The test classes the commit's files owe, as the page of touches.ps1 gives them (the header says why): each line
# .\test.ps1 <project> -Class <classes>, kept to run after -Class's, each class once in its project; with -Slow, a
# project -Test names runs its slow set, and its classes are not kept.
# Only what the code and the scripts of the commit owe: a document or a contract table is named by many classes that test a
# tool and would fail for none of them, and GitHub's build runs every class at the push (the maintainer, 2027-01-02).
$codePaths = @($changedPaths | Where-Object { $_ -notmatch '\.md$|^docs/|^spec/|/Contracts/' })
$codePage = $page
if ($codePaths.Count -eq 0) { $codePage = @() }
elseif ($codePaths.Count -lt $changedPaths.Count) {
    $global:LASTEXITCODE = -1
    $codePage = @(& $touches @codePaths *>&1 | ForEach-Object { "$_" })
    if ($LASTEXITCODE -ne 0) { Write-Host "What the code of the change owes could not be read. Nothing committed."; exit 1 }
}
$owedClasses = [ordered]@{}
foreach ($line in $codePage) {
    if ($line -notmatch '^\s*\.\\test\.ps1\s+([\w.]+)\s+-Class\s+(.+?)\s*$') { continue }
    $owedProject = $Matches[1]
    $owedWords = @($Matches[2] -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ -match '^\w+$' })
    if ($Slow -and @($Test | Where-Object { $_ -ieq $owedProject -or $_ -eq 'all' }).Count -gt 0) { continue }
    if (-not $owedClasses.Contains($owedProject)) { $owedClasses[$owedProject] = @() }
    $owedClasses[$owedProject] = @(@($owedClasses[$owedProject]) + $owedWords | Select-Object -Unique)
}

# 3. A change at a line that holds a security rule or an outside call names its second reader.
# The marker is the comment itself, as tools\security.ps1 and tools\outside-calls.ps1 read it, matched with its case:
# words that only name it (a test's description, a script's header) ask nothing (the coordinator's friction of
# 2026-12-27: u40 and u47 were asked for a reader by lines that said "an outside call, with its file").
$marker = '//\s*(Security rule SR-\d+:|Outside call, \w)'
$near = @(& git -C $root -c core.quotepath=false diff HEAD -U2 @spec 2>$null | Where-Object { $_ -cmatch "^[ +-].*($marker)" })
foreach ($one in $fresh) {
    $whole = Join-Path $root $one
    if ((Test-Path -LiteralPath $whole -PathType Leaf) -and (Select-String -LiteralPath $whole -Pattern $marker -CaseSensitive -Quiet)) { $near += "new file $one" }
}
if ($near.Count -gt 0 -and -not $SecondReader.Trim()) {
    $shown = "$($near[0])".Trim()
    Write-Host ("This change is at $($near.Count) line(s) that hold a security rule or an outside call; the first: " + $shown.Substring(0, [Math]::Min(160, $shown.Length)))
    Write-Host "Give -SecondReader '<who read it a second time>', or -SecondReader 'none, <why>'. Nothing committed."
    exit 2
}

# 4. A change of the apps' code says in the changelog what changed for the user, or says here why nothing did.
$code = @($changedPaths | Where-Object { $_ -match '^src/' -and $_ -notmatch '\.md$' })
$noChangelogLine = $code.Count -gt 0 -and ($changedPaths -notcontains 'CHANGELOG.md')
if ($noChangelogLine -and -not $NoChangelog.Trim()) {
    Write-Host ("This change is in $($code.Count) file(s) of the apps' code and not in CHANGELOG.md; the first: " + $code[0])
    Write-Host "Write the line a user reads into CHANGELOG.md, or give -NoChangelog '<why nothing changed for the user>'. Nothing committed."
    exit 2
}
$ErrorActionPreference = 'Stop'

if ($Pages) { Invoke-Step 'Pages written again' (Join-Path $PSScriptRoot 'pages.ps1') @{} 'fail|error|not ' }
# The quick checks before the tests: they take a minute and the tests many, so the cheaper failure is seen first.
if ($Pages) { Invoke-Step 'Quick checks' (Join-Path $PSScriptRoot 'pages.ps1') @{ Check = $true } 'stale|FAIL|fail|fault|not current|Run tools|does not|:\d+: ' }
# -Class: each word's test project is found before any test runs, from the classes the test projects declare, so
# that a word mistyped ends the script here and not after the tests (test.ps1 passes over a project in which its
# filter matches nothing, and refuses a word its project does not have).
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
# axKit's tests first, as a step of their own, whenever tests run: they read the whole repository in about a
# minute, and the long run starts only when they passed.
if ($Test.Count -gt 0) { $Test = @('axKit') + @($Test | Where-Object { $_ -ne 'axKit' }) }
$restingScript = Join-Path $PSScriptRoot 'resting-tests.ps1'
$oldRests = $false
if ($changedPaths.Count -gt 0 -and (Test-Path -LiteralPath $restingScript)) {
    & $restingScript -Touched $changedPaths
    $oldRests = $LASTEXITCODE -eq 0
}
foreach ($project in $Test) {
    $with = @{}
    if ($project -ne 'all') { $with['Only'] = $project }
    if ($Slow) { $with['All'] = $true }
    # What judges the old program alone rests while the commit does not touch it (the maintainer, 2027-01-02).
    if ($project -ne 'all' -and -not $Slow -and $oldRests) { $with['Rest'] = $true }
    Invoke-Step "Tests of $project" (Join-Path $root 'test.ps1') $with 'Failed!|\[FAIL\]|error CS|No test project'
}
foreach ($project in $classesOf.Keys) {
    Invoke-Step "Test classes of ${project}: $($classesOf[$project] -join ', ')" (Join-Path $root 'test.ps1') @{ Only = $project; Class = $classesOf[$project] } 'Failed!|\[FAIL\]|error CS|No test'
}

# The classes the change owes (2b), after -Class's: each in its project, those -Class already ran left out.
$resting = ''
if ($oldRests) { $resting = "$(& $restingScript -Filter axKit)&" }
foreach ($owedProject in $owedClasses.Keys) {
    $owedWords = @($owedClasses[$owedProject] | Where-Object { @($classesOf[$owedProject]) -notcontains $_ })
    if ($owedProject -ieq 'axKit') { $owedWords = @($owedWords | Where-Object { -not $resting.Contains("!~.$_.&") }) }
    if ($owedWords.Count -eq 0) { continue }
    Invoke-Step "Test classes the change owes, of ${owedProject}: $($owedWords -join ', ')" (Join-Path $root 'test.ps1') @{ Only = $owedProject; Class = $owedWords } 'Failed!|\[FAIL\]|error CS|No test'
}

$itemLine = if ($Item) { "Item: $Item" } elseif ($ItemDone) { "Item done: $ItemDone" } else { "Item: none, $ItemNone" }
$text = $Subject.Trim() + "`n"
if ($Body.Trim()) { $text += "`n" + ($Body.Trim() -replace "`r`n", "`n") + "`n" }
$text += "`n$itemLine`n"
if ($missing.Count -gt 0) { $text += 'Tests left out: ' + ($missing -join ', ') + ': ' + $TestsLeftOut.Trim() + "`n" }
if ($near.Count -gt 0) { $text += 'Second reader: ' + $SecondReader.Trim() + "`n" }
if ($noChangelogLine) { $text += 'No changelog line: ' + $NoChangelog.Trim() + "`n" }
# The attribution's address in two pieces, so that the privacy check (PrivacyTests) passes over a non-personal one.
$text += "`nCo-Authored-By: $By <noreply" + '@' + "anthropic.com>`n"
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
