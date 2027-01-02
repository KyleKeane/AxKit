<#
.SYNOPSIS
Prints, for a file, a folder or an app, everything a change there touches and owes: the apps reached, the security
rules, data places and outside calls in the files, the tests to run, the window scripts owed, the documents and the
open items that name it; or checks that the page can be printed (-Check).

.DESCRIPTION
The repository has one page for each question (the rules, the components, the data map, the security record, the
outside calls, the open items), and before a change they were joined by hand, with one forgotten. This script joins
them and owns no knowledge of its own: each line is read from a source that exists (tools\apps.ps1 for the apps,
docs\axKit\components.json for the window types and the apps on them, docs\axKit\security.json, docs\axKit\data-map.json,
the comments "Security rule SR-n:", "Data written, <place>:" and "Outside call, <kind>, <what>:" of the files, the
test projects, tests\scripts, the apps' documents, and the priorities list beside the repository). The list of the apps,
one of the three JSON files or the folder tests that is not there is read as empty and named in one line before the
page, "Not there, so read as empty: <names>"; a single test project, script folder or document that is not there gives
no line and is not named. With no components.json a file of AxKit.Forms reaches every app. A list of the apps or a JSON
file that is there and does not read stops the script.

A name is a path (a file or a folder, from the repository's top or from the current folder) or an app (axList, task,
AxList). For a file of AxKit.Forms named after a window type (ItemForm.Mcp.cs is ItemForm) the apps reached are those
on that type; for any other shared file (AxKit.Core, AxKit.Forms, AxKit) every app. The tests to run are the file's
own test project and, for a shared file, the test project of each app reached whose tests name the file's type.
Beside them, from every test project: the slow classes that hold a file (marked [Trait("Speed", "Slow")], which a
plain test.ps1 leaves out, found by the file's name in their source or, for a file of src, its type), and the other
classes that only name a file by name in a project the tests above do not take (a ratchet list such as HandKeyTests', a
text of the file): counted in one line, never named or run here, since GitHub's build runs them at the push (the record
of 2026-12-29: runs that name a class of the tools took 42.8 of 60.2 test hours, %TEMP%\axkit-work\prune-inventory-1229.md);
one that starts or dot-sources a changed script ("Runs it") or walks every file of the folder keeps its run line, and
the slow classes keep theirs, each project's with the test.ps1 -Class line; and, for a file under src or
tests, the classes of a project the tests above do not take that read every file of that folder (a ratchet over all
the code such as HandKeyTests', a check of words or notes such as CasesTests and NotesTests, a check of every test
such as TempFolderTests: a source that walks all the folder's files, found by what it reads), one line a project with
their names and the line that runs them: .\test.ps1 AxKit for axKit's own tests, which read the repository in about a
minute, else the project's -Class line. commit.ps1 does not run them (the maintainer's word of 2026-12-24): GitHub's
build is their first run unless they are run here. The lines that run the classes of those three kinds are in two
parts. "Runs it" is for a changed script under tools: the classes that start or dot-source it by name (their source
gives the name to Path.Combine or to a call that runs a script). A builder runs these lines first, since they show
the script's own failures soonest. "Reads every file" runs the others: the slow classes and those that read every file
of its folder. The hand-back runs both. The parts, in order, each only when it has a line: Belongs to, Security rules
here, Data written here, Outside calls here, Tests to run, Runs it, Reads every file, Slow classes that hold it,
Classes that name it, Classes that read every file of its folder, Window scripts owed, Documents, Open items that
name it. Where the priorities list is not beside the repository, the last part is left out.

A path that is not on disk (a file the work will create: a name with a \, a / or an extension), given beside a path or
an app that is, does not stop the call: before the page, each is named on a line of its own, "New, not on disk yet:
<path>; what it reaches is named once it exists", and the rest are answered (exit code 0). A call that has such paths
and no path on disk and no app is refused (exit code 1), as is a word that is no path and no app. An app of the list
with no folder in src is refused as well, in one line that says so.

-Changed takes the files changed since the merge base of HEAD and origin/main (so that a commit pushed to origin/main
after the worktree was made is not counted as its change), committed or not, and the untracked ones (bin, obj and the
generated pages left out, those that tools\pages.ps1 -Written names), and prints one page for all of them. Where there
is no origin/main, it takes the files changed against origin/main as before.

-Check prints no page: for each project folder under src it makes the page in memory and fails, with the folder and
the error, when one cannot be made, when components.json, security.json or data-map.json is there and cannot be read,
and when src has no project folder, since it then looked at nothing. Exit code 0 when all is well, 1 otherwise. Nothing is written to disk. The script stays ASCII.

.EXAMPLE
  .\tools\touches.ps1 src\AxKit.Core\ToolDoor.cs   the rules, tests and apps of one file
  .\tools\touches.ps1 axList                       an app: its documents, tests and window scripts
  .\tools\touches.ps1 -Changed                     what the work in hand touches
  .\tools\touches.ps1 -Check                       the page can be printed for every project folder

.ROLE
  Group: find
  For: builder, coordinator, writer
  Example: .\tools\touches.ps1 src\AxKit.Core\ToolDoor.cs
#>
[CmdletBinding()]
param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Target = @(), [switch]$Changed, [switch]$Check)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')
. (Join-Path $PSScriptRoot 'apps.ps1')

$sharedProjects = 'AxKit.Core', 'AxKit.Forms', 'AxKit'
$windowTypes = 'AxKitForm', 'ConversationForm', 'ConsoleForm', 'ItemForm', 'TextEditorForm', 'HotkeyForm'

# The generated pages, from the one list of them, tools\pages.ps1 -Written (a list kept here drifted from it), each as
# a pattern of a path with backslashes: "*" is any name within one folder.
function Get-GeneratedPatterns {
    $patterns = @()
    foreach ($line in @(& (Join-Path $PSScriptRoot 'pages.ps1') -Written)) {
        $path = ([string]$line).Trim().Replace('/', '\')
        if (-not $path) { continue }
        $patterns += '^' + ([regex]::Escape($path) -replace '\\\*', '[^\\]*') + '$'
    }
    return $patterns
}

function Test-Generated([string]$Path, [string[]]$Patterns) {
    foreach ($pattern in $Patterns) {
        if ([regex]::IsMatch($Path, $pattern, [Text.RegularExpressions.RegexOptions]::IgnoreCase)) { return $true }
    }
    return $false
}

# The sources that are not there, read as empty and named in one line (Get-AbsentLine), never passed over unsaid.
$absent = New-Object System.Collections.Generic.List[string]
function Read-Json([string]$Relative) {
    if (-not (Test-Path -LiteralPath (Join-Path $root $Relative))) { $absent.Add($Relative); return $null }
    return (Get-Content -LiteralPath (Join-Path $root $Relative) -Raw -Encoding UTF8 | ConvertFrom-Json)
}
function Get-AbsentLine {
    if ($absent.Count -gt 0) { return "Not there, so read as empty: $($absent -join ', ')" }
}

function Get-Sources {
    $apps = @()
    if (Get-AxKitAppsFile $root) { $apps = @(Get-AxKitApps $root) } else { $absent.Add('the list of the apps') }
    $read = [pscustomobject]@{
        Apps = $apps
        Components = Read-Json 'docs\axKit\components.json'
        Security = Read-Json 'docs\axKit\security.json'
        DataMap = Read-Json 'docs\axKit\data-map.json'
    }
    if (-not (Test-Path -LiteralPath (Join-Path $root 'tests'))) { $absent.Add('tests') }
    return $read
}

function Get-Cut([string]$Text, [int]$Length) {
    if ($Text.Length -le $Length) { return $Text }
    return $Text.Substring(0, $Length).TrimEnd() + '...'
}

# A name as a repository-relative path (a file or a folder), or $null.
function Resolve-Path-Name([string]$Word) {
    foreach ($base in @($root, (Get-Location).ProviderPath)) {
        $full = Join-Path $base $Word
        if (Test-Path -LiteralPath $full) {
            $full = [IO.Path]::GetFullPath((Resolve-Path -LiteralPath $full).ProviderPath).TrimEnd('\')
            if ($full -eq $root) { return '' }
            if ($full.StartsWith($root + '\', [StringComparison]::OrdinalIgnoreCase)) { return $full.Substring($root.Length + 1) }
        }
    }
    return $null
}

function Find-App($Sources, [string]$Word) {
    return @($Sources.Apps | Where-Object { $_.Name -ieq $Word -or $_.Verb -ieq $Word -or $_.Project -ieq $Word })
}

# The files (repository-relative) of a path: a folder means its files, without bin and obj.
function Get-FilesOf([string]$Relative) {
    $full = Join-Path $root $Relative
    if (Test-Path -LiteralPath $full -PathType Leaf) { return @($Relative) }
    $list = @()
    foreach ($file in Get-ChildItem -LiteralPath $full -Recurse -File) {
        $part = $file.FullName.Substring($root.Length + 1)
        if ($part -match '(^|\\)(bin|obj)\\') { continue }
        $list += $part
    }
    return $list
}

function Get-ChangedFiles {
    $names = @()
    $ErrorActionPreference = 'Continue'
    # From the merge base of HEAD and origin/main, so that a commit pushed to origin/main after this branch was made
    # is not counted as the branch's change; with no origin/main (or no common commit) the base is origin/main as it was.
    $base = 'origin/main'
    $mergeBase = @(& git -C $root merge-base HEAD origin/main 2>$null)
    if ($LASTEXITCODE -eq 0 -and $mergeBase.Count -eq 1 -and ([string]$mergeBase[0]).Trim()) { $base = ([string]$mergeBase[0]).Trim() }
    $names += @(& git -C $root diff --name-only $base)
    $names += @(& git -C $root ls-files --others --exclude-standard)
    $ErrorActionPreference = 'Stop'
    $generated = @(Get-GeneratedPatterns)
    $list = @()
    foreach ($one in $names) {
        $part = ([string]$one).Trim().Replace('/', '\')
        if (-not $part) { continue }
        if ($part -match '(^|\\)(bin|obj)\\') { continue }
        if (Test-Generated $part $generated) { continue }
        if (-not (Test-Path -LiteralPath (Join-Path $root $part) -PathType Leaf)) { continue }
        $list += $part
    }
    return $list
}

# The project folder of a file under src ("AxList.Core"), or ''.
function Get-ProjectOf([string]$File) {
    $parts = $File.Split('\')
    if ($parts.Count -ge 3 -and $parts[0] -eq 'src') { return $parts[1] }
    return ''
}

# The type of a file: its name up to the first full stop.
function Get-TypeOf([string]$File) {
    $leaf = Split-Path -Leaf $File
    $dot = $leaf.IndexOf('.')
    if ($dot -lt 1) { return $leaf }
    return $leaf.Substring(0, $dot)
}

# The apps a file of src reaches: its own for an app's project, by window type for AxKit.Forms, else every app.
function Get-AppsReached($Sources, [string]$File) {
    $project = Get-ProjectOf $File
    if (-not $project) { return @() }
    if ($sharedProjects -notcontains $project) {
        $own = $project -replace '\.Core$', ''
        return @($Sources.Apps | Where-Object { $_.Project -ieq $own })
    }
    if ($project -eq 'AxKit.Forms') {
        $type = Get-TypeOf $File
        $form = $windowTypes | Where-Object { $type -ieq $_ } | Select-Object -First 1
        if ($form -and $form -ne 'AxKitForm' -and $Sources.Components) {
            $kind = ''
            foreach ($one in $Sources.Components.'window types') {
                if ($one.class -eq $form -or $one.'with a program' -eq $form) { $kind = $one.id }
            }
            # An app is on the type by its window ("type") or by a second window ("second type", axTemplate's launcher).
            $names = @($Sources.Components.apps | Where-Object { $_.type -eq $kind -or $_.'second type' -eq $kind } | ForEach-Object { $_.app })
            return @($Sources.Apps | Where-Object { $names -contains $_.Name })
        }
    }
    return @($Sources.Apps)
}

function Add-Line($Part, [string]$Text) {
    if (-not $Part.Contains($Text)) { $Part[$Text] = $true }
}

function Get-TextLines([string]$File) {
    return [IO.File]::ReadAllLines((Join-Path $root $File))
}

# The test files of a test project, read once: path to text. With them, found once as well, since -Check asks again
# for every file of every project folder (measured 2026-12-20): the test classes each file declares, "class
# <name>Tests", in its order ($testClasses, path to names), and, case aside, the names before "Tests" of the classes
# the project's files declare ($testedTypes, project to names), which is what -match "class <type>Tests\b" asked of
# each file in turn for a type of word characters alone.
$testCache = @{}
$testClasses = @{}
$testedTypes = @{}
# And the project's texts joined into one, a NUL between two files, with where each file starts and its path in the
# same order ($testJoined, project to an object of Text, Starts and Paths): a type is searched for once in the whole and
# then only in the files it occurs in, in place of a search of every file for every file of src.
$testJoined = @{}
# A test's code with its string literals emptied (a raw string of three or more quotes, a verbatim string, an ordinary
# string; a char literal is passed over so '"' opens none): a class named inside a stand-in source is no class.
$stringLiteral = New-Object regex '("{3,})[\s\S]*?\1|@"(?:[^"]|"")*"|"(?:[^"\\\r\n]|\\.)*"|''(?:[^''\\\r\n]|\\.)''', 'Compiled'
function Remove-StringLiterals([string]$Text) {
    return $stringLiteral.Replace($Text, { param($m) if ($m.Value.StartsWith("'")) { $m.Value } else { '""' } })
}
function Get-TestTexts([string]$Project) {
    if (-not $testCache.ContainsKey($Project)) {
        $texts = @{}
        $named = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
        $folder = Join-Path $root "tests\$Project"
        if (Test-Path -LiteralPath $folder) {
            foreach ($file in Get-ChildItem -LiteralPath $folder -Recurse -Filter *.cs -File) {
                if ($file.FullName -match '\\(bin|obj)\\') { continue }
                $text = [IO.File]::ReadAllText($file.FullName)
                $texts[$file.FullName] = $text
                $code = Remove-StringLiterals $text
                $testClasses[$file.FullName] = @(foreach ($class in [regex]::Matches($code, 'class (\w+Tests)\b')) { $class.Groups[1].Value })
                foreach ($class in [regex]::Matches($code, 'class (\w+)Tests\b', 'IgnoreCase')) { [void]$named.Add($class.Groups[1].Value) }
            }
        }
        $whole = New-Object System.Text.StringBuilder
        $starts = New-Object System.Collections.Generic.List[int]
        $paths = New-Object System.Collections.Generic.List[string]
        foreach ($path in $texts.Keys) {
            $starts.Add($whole.Length)
            $paths.Add($path)
            [void]$whole.Append($texts[$path]).Append([char]0)
        }
        $testCache[$Project] = $texts
        $testedTypes[$Project] = $named
        $testJoined[$Project] = [pscustomobject]@{ Text = $whole.ToString(); Starts = $starts.ToArray(); Paths = $paths.ToArray() }
    }
    return $testCache[$Project]
}

# The paths of the project's test files that name the type as a word (\b<type>\b), each once: the files whose text
# holds it, found in the joined text, then each searched by the pattern. Kept for the run by project and type, since
# the files of one type (a partial class) ask the same; and whether each test project's folder is there.
$namingFiles = @{}
$testFolderThere = @{}
function Get-FilesNaming([string]$Project, [string]$Type) {
    $memo = $Project + '|' + $Type
    if (-not $namingFiles.ContainsKey($memo)) {
        $joined = $testJoined[$Project]
        $naming = New-Object System.Collections.Generic.List[string]
        $pattern = '\b' + [regex]::Escape($Type) + '\b'
        $at = $joined.Text.IndexOf($Type, [StringComparison]::Ordinal)
        while ($at -ge 0) {
            $place = [Array]::BinarySearch($joined.Starts, $at)
            if ($place -lt 0) { $place = (-bnot $place) - 1 }
            $path = $joined.Paths[$place]
            if ([regex]::IsMatch($testCache[$Project][$path], $pattern)) { $naming.Add($path) }
            if ($place + 1 -ge $joined.Starts.Count) { break }
            $at = $joined.Text.IndexOf($Type, $joined.Starts[$place + 1], [StringComparison]::Ordinal)
        }
        $namingFiles[$memo] = $naming.ToArray()
    }
    return $namingFiles[$memo]
}

# The open items of the priorities list, each with its title and where it is written: read once a run, since -Check
# makes a page for every project folder and the list was read again for each (1.5 s a read, 38 folders: half of the
# check's time, measured 2026-12-20). Null where the list is not beside the repository.
$openItemsRead = $false
$openItems = $null
function Read-OpenItems {
    if ($script:openItemsRead) { return }
    $lists = $null
    try {
        . (Join-Path $PSScriptRoot 'siblings.ps1')
        . (Join-Path $PSScriptRoot 'items.ps1')
        $lists = Join-Path (Get-BesideFolder 'axkit-management') 'priorities'
    } catch { $lists = $null }
    $found = $null
    if ($lists -and (Test-Path -LiteralPath $lists)) {
        $found = @(Get-ListItems $lists | Where-Object { -not (Get-ItemValue $_.Document 'Done') } | ForEach-Object {
            [pscustomobject]@{ Title = $_.Title; Where = [string](Get-ItemValue $_.Document 'Where it is written') }
        })
    }
    $script:openItems = $found
    $script:openItemsRead = $true
}

# Every test class of every test project, read once a run: its project ($classProject), whether it is of the slow set,
# marked [Trait("Speed", "Slow")] ($classSlow), and an index of the files the test sources name ($namedBy): each name
# of a file with its extension that a test source holds (a file's name, or a path with / or \, as a string or in
# Path.Combine's parts), by the name and by the path with /, to the classes of that source file. A slow class is left
# out of a plain test.ps1 run, so a change to a file only it holds reached GitHub's build untested (2026-12-22: tools\
# pages.ps1 and PagesScriptTests); a class of another project that lists a file by name (a ratchet, HandKeyTests'
# count of PictureText.cs, 2026-12-23) was not named by the type search of the file's own project.
# With them, the classes that read every file of src or of tests ($classReads, class to the top folders read): a
# ratchet over all the code, a check of words or notes, a check of every test. Such a class names no file, so a change
# to a file it reads was not named for it (2026-12-23: a builder's new test made a temp folder TempFolderTests does not
# allow, and a rename failed CasesTests at the commit, each after the builder's own project's tests had passed).
$allTestsRead = $false
$classProject = @{}
$classSlow = @{}
$namedBy = @{}
$leafCount = @{}
$classReads = @{}
# And the classes that start or dot-source a script by its name ($ranBy, the script's file name to classes): the name
# given last to Path.Combine (not one that only reads, copies or asks for the file) or to a call whose name holds Run,
# Start or Script. A comment's line is left out.
$ranBy = @{}
$commentLine = New-Object regex '(?m)^[ \t]*//.*$', 'Compiled'
$scriptStarts = @(
    (New-Object regex '(?<!(?:ReadAllText|ReadAllLines|ReadLines|ReadAllBytes|Copy|Exists)\(\s*(?:System\.IO\.)?)Path\.Combine\((?:(?>[^()",]+)|(?>"[^"\r\n]*")|\([^()]*\)|,)*?,\s*@?"(?:[\w.-]*[\\/]+)*([\w.-]+\.ps1)"\s*\)', 'Compiled'),
    (New-Object regex '\b\w*(?:Run|Start|Script)\w*\(\s*(?:[\w.]+(?:\(\))?\s*,\s*){0,3}@?"(?:tools[\\/]+(?:hooks[\\/]+)?)?([\w.-]+\.ps1)"', 'Compiled')
)

# The top folders, src and tests, whose every file a test source reads: a walk of all of a folder's files
# (SearchOption.AllDirectories, SourceTexts.LiteralsUnder or WriteSites.Sources in the source), the folder named as the
# last part of its path ("src") or, for WriteSites.Sources, given by no second value (src). A source that walks another
# folder and names "src" for one file is counted too: a class too many is named, never one too few.
function Get-FoldersRead([string]$Text) {
    $found = @()
    if (-not [regex]::IsMatch($Text, 'AllDirectories|LiteralsUnder\(|WriteSites\.Sources\(')) { return $found }
    if ([regex]::IsMatch($Text, '"src"\s*\)|WriteSites\.Sources\(\s*[\w.]+(?:\(\))?\s*\)')) { $found += 'src' }
    if ([regex]::IsMatch($Text, '"tests"\s*\)')) { $found += 'tests' }
    return $found
}
function Read-AllTests {
    if ($script:allTestsRead) { return }
    $script:allTestsRead = $true
    $testsFolder = Join-Path $root 'tests'
    if (-not (Test-Path -LiteralPath $testsFolder)) { return }
    # A name of a file: a word of letters, digits, /, \, - and inner full stops, taken whole (atomic, from its start:
    # a pattern that backtracked took six seconds over the tests), that ends with one of the extensions.
    $fileNamePattern = New-Object regex '(?<![\w./\\-])(?>(?:[\w/\\-]|\.(?=[\w/\\-]))+)(?<=\.(?:cs|ps1|json|md|txt|csproj|props|vt))', 'Compiled'
    foreach ($projectFolder in Get-ChildItem -LiteralPath $testsFolder -Directory) {
        foreach ($file in Get-ChildItem -LiteralPath $projectFolder.FullName -Recurse -Filter *.cs -File) {
            if ($file.FullName -match '\\(bin|obj)\\') { continue }
            $text = [IO.File]::ReadAllText($file.FullName)
            # A class declared at a line's start, with its modifiers: one named inside a test's string (a planted
            # source, "public sealed class KnownTests") is none.
            $classes = @(foreach ($class in [regex]::Matches((Remove-StringLiterals $text), '(?m)^[ \t]*(?:(?:public|internal|private|sealed|static|partial|abstract|file)[ \t]+)*class (\w+Tests)\b')) { $class.Groups[1].Value })
            if ($classes.Count -eq 0) { continue }
            foreach ($class in $classes) { if (-not $script:classProject.ContainsKey($class)) { $script:classProject[$class] = $projectFolder.Name } }
            foreach ($slow in [regex]::Matches($text, '\[Trait\("Speed",\s*"Slow"\)\][^{;]*?\bclass (\w+Tests)\b')) { $script:classSlow[$slow.Groups[1].Value] = $true }
            foreach ($folder in @(Get-FoldersRead $text)) {
                foreach ($class in $classes) {
                    if (-not $script:classReads.ContainsKey($class)) { $script:classReads[$class] = @() }
                    if ($script:classReads[$class] -notcontains $folder) { $script:classReads[$class] += $folder }
                }
            }
            $code = $commentLine.Replace($text, '')
            foreach ($start in $scriptStarts) {
                foreach ($match in $start.Matches($code)) {
                    $script = $match.Groups[1].Value.ToLowerInvariant()
                    if (-not $ranBy.ContainsKey($script)) { $ranBy[$script] = @{} }
                    foreach ($class in $classes) { $ranBy[$script][$class] = $true }
                }
            }
            foreach ($name in $fileNamePattern.Matches($text)) {
                $path = ($name.Value -replace '\\\\', '/') -replace '\\', '/'
                foreach ($key in @($path, ($path -split '/')[-1])) {
                    if (-not $script:namedBy.ContainsKey($key)) { $script:namedBy[$key] = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal) }
                    foreach ($class in $classes) { [void]$script:namedBy[$key].Add($class) }
                }
            }
        }
    }
    # How many files of the repository carry each name: a name two files carry (CLAUDE.md, SPEC.md) is looked up by its
    # path alone.
    $ErrorActionPreference = 'Continue'
    foreach ($tracked in @(& git -C $root ls-files 2>$null)) {
        $leaf = (([string]$tracked) -split '/')[-1]
        $script:leafCount[$leaf] = 1 + [int]$script:leafCount[$leaf]
    }
}

# The test classes whose sources name the file: by its name, or by its path with / when two files carry the name.
function Get-ClassesNaming([string]$File) {
    if (-not $script:allTestsRead) { Read-AllTests }
    $path = $File.Replace('\', '/')
    $leaf = $path.Substring($path.LastIndexOf('/') + 1)
    $key = $leaf
    if ([int]$leafCount[$leaf] -gt 1) { $key = $path }
    if (-not $namedBy.ContainsKey($key)) { return @() }
    return @($namedBy[$key])
}

# The line that runs some classes of one test project: test.ps1 takes the project's folder name without ".Tests".
function Get-ClassRunLine([string]$Project, [string[]]$Classes) {
    return ".\test.ps1 $($Project -replace '\.Tests$', '') -Class " + ((@(Sort-Ordinal $Classes)) -join ', ')
}

function Get-TestProjectOf([string]$Project) {
    if ($sharedProjects -contains $Project) { return 'AxKit.Tests' }
    return ($Project -replace '\.Core$', '') + '.Tests'
}

# The page for these files as parts: an ordered list of (title, lines).
function Get-Page($Sources, [string[]]$Files) {
    $belongs = [ordered]@{}; $rules = [ordered]@{}; $data = [ordered]@{}; $calls = [ordered]@{}
    $tests = [ordered]@{}; $scripts = [ordered]@{}; $docs = [ordered]@{}; $items = [ordered]@{}
    $slowPart = [ordered]@{}; $namedPart = [ordered]@{}; $readPart = [ordered]@{}
    $runsPart = [ordered]@{}; $everyPart = [ordered]@{}
    $reachedAll = @{}
    $testProjects = @{}
    $hits = @{}
    $words = @()
    $byName = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)

    foreach ($file in $Files) {
        foreach ($class in @(Get-ClassesNaming $file)) { [void]$byName.Add($class) }
        $project = Get-ProjectOf $file
        $reached = @(Get-AppsReached $Sources $file)
        foreach ($app in $reached) { $reachedAll[$app.Name] = $app }

        # 1. Belongs to
        if ($project) {
            $own = @($Sources.Apps | Where-Object { $_.Project -ieq ($project -replace '\.Core$', '') })
            if ($sharedProjects -contains $project) {
                $kind = "shared code, reaches $($reached.Count) app(s): " + ((Sort-Ordinal @($reached | ForEach-Object { $_.Name })) -join ', ')
                if ($project -eq 'AxKit.Forms') { $kind = "shared code ($(Get-TypeOf $file)), reaches $($reached.Count) app(s): " + ((Sort-Ordinal @($reached | ForEach-Object { $_.Name })) -join ', ') }
                Add-Line $belongs "src\$project $kind"
            } elseif ($own.Count -gt 0) {
                Add-Line $belongs "src\$project is the code of $($own[0].Name)"
            } else {
                Add-Line $belongs "src\$project"
            }
        } else {
            $top = $file.Split('\')[0]
            $what = switch ($top) { 'tools' { 'a tool' } 'tests' { 'a test' } 'docs' { 'a document' } default { 'outside src' } }
            Add-Line $belongs "$file is $what"
        }

        # 2 to 4: the comments of the files of src
        # Only a file that holds one of the three markers is read line by line: each pattern below needs its words.
        $markedLines = @()
        if ($file -like 'src\*.cs') {
            $fileLines = Get-TextLines $file
            $whole = [string]::Join("`n", $fileLines)
            if ($whole.Contains('Security rule ') -or $whole.Contains('Data written, ') -or $whole.Contains('Outside call, ')) { $markedLines = $fileLines }
        }
        if ($markedLines.Count -gt 0) {
            foreach ($line in $markedLines) {
                $found = [regex]::Match($line, '//\s*Security rule (SR-\d+):')
                if ($found.Success) {
                    $rule = $Sources.Security.rules | Where-Object { $_.id -eq $found.Groups[1].Value } | Select-Object -First 1
                    if ($rule) { Add-Line $rules ("$($rule.id): $(Get-Cut $rule.rule 150) Held by: $(@($rule.heldBy) -join ', ')") }
                    else { Add-Line $rules "$($found.Groups[1].Value): not in security.json" }
                }
                $found = [regex]::Match($line, 'Data written, ([\w-]+):')
                if ($found.Success) {
                    $place = $Sources.DataMap.places | Where-Object { $_.id -eq $found.Groups[1].Value } | Select-Object -First 1
                    if ($place) { Add-Line $data ("$($place.id), $($place.kind), personal: $(Get-Cut ([string]$place.personal) 70)") }
                    else { Add-Line $data "$($found.Groups[1].Value): not in data-map.json" }
                }
                $found = [regex]::Match($line, 'Outside call, (\w[\w ]*), ([^:]+):')
                if ($found.Success) { Add-Line $calls "$($found.Groups[1].Value), $($found.Groups[2].Value)" }
            }
        }

        # 5. Tests: the project, and the classes that name the file's type
        # A shared file's type is named by the tests of the apps it reaches as well (axPass's guard of every field of
        # the item window names ItemForm): such a project is owed too. Measured 2026-12-19: a change to ItemForm was
        # committed with the tests this page named, axKit's and axFile's, and GitHub's build failed in AxPass.Tests.
        if ($project) {
            $type = Get-TypeOf $file
            # A type of word characters alone is looked up among the names the project's tests declare ($testedTypes).
            $wordType = [regex]::IsMatch($type, '^\w+\z')
            $candidates = @(Get-TestProjectOf $project)
            if ($sharedProjects -contains $project) {
                foreach ($app in $reached) {
                    if ($candidates -notcontains "$($app.Project).Tests") { $candidates += "$($app.Project).Tests" }
                }
            }
            for ($index = 0; $index -lt $candidates.Count; $index++) {
                $testProject = $candidates[$index]
                if (-not $testFolderThere.ContainsKey($testProject)) { $testFolderThere[$testProject] = Test-Path -LiteralPath (Join-Path $root "tests\$testProject") }
                if (-not $testFolderThere[$testProject]) { continue }
                # The project's own tests are owed whatever they name; an app's only when they name the type.
                if ($index -eq 0) { $testProjects[$testProject] = $true }
                $texts = Get-TestTexts $testProject
                foreach ($path in (Get-FilesNaming $testProject $type)) {
                    $testProjects[$testProject] = $true
                    foreach ($key in $testClasses[$path]) {
                        $weight = if ($key.StartsWith($type, [StringComparison]::Ordinal)) { 100 } else { 1 }
                        $hits[$key] = $weight + [int]$hits[$key]
                    }
                }
                if ($index -gt 0) { continue }
                if ($wordType) {
                    if ($testedTypes[$testProject].Contains($type) -and $words -notcontains $type) { $words += $type }
                    continue
                }
                foreach ($path in $texts.Keys) {
                    if ($texts[$path] -match "class $([regex]::Escape($type))Tests\b" -and $words -notcontains $type) { $words += $type }
                }
            }
        }

        # 7. Documents of a shared project's file
        if ($sharedProjects -contains $project) {
            $notes = Join-Path $root "src\$project\notes"
            if (Test-Path -LiteralPath $notes) {
                $type = Get-TypeOf $file
                foreach ($note in Get-ChildItem -LiteralPath $notes -File) {
                    if ([regex]::IsMatch([IO.File]::ReadAllText($note.FullName), '\b' + [regex]::Escape($type) + '\b')) { Add-Line $docs "src\$project\notes\$($note.Name)" }
                }
            }
        }
        if ($project -eq 'AxKit.Forms') {
            Add-Line $docs 'src\AxKit.Forms\CLAUDE.md'
            Add-Line $docs 'docs\axKit\SPEC.md'
        }
        if ($project -and ($sharedProjects -notcontains $project)) {
            foreach ($app in $reached) {
                foreach ($leaf in 'SPEC.md', 'user-guide.md', 'nvda-test-plan.md') {
                    if (Test-Path -LiteralPath (Join-Path $root "docs\$($app.Name)\$leaf")) { Add-Line $docs "docs\$($app.Name)\$leaf" }
                }
                foreach ($folder in "src\$($app.Project)", "src\$($app.Project).Core") {
                    if (Test-Path -LiteralPath (Join-Path $root "$folder\CLAUDE.md")) { Add-Line $docs "$folder\CLAUDE.md" }
                }
            }
        }
    }

    # 5. the tests, assembled
    foreach ($testProject in Sort-Ordinal @($testProjects.Keys)) { Add-Line $tests "tests\$testProject" }
    $ordered = @(Sort-Ordinal @($hits.Keys) { '{0:D6}' -f (999999 - $hits[$_]) + "`t" + $_ })
    if ($ordered.Count -gt 12) { $ordered = @($ordered | Select-Object -First 12) }
    foreach ($class in $ordered) { Add-Line $tests "class $class" }
    if ($testProjects.Count -gt 0) {
        $first = @(Sort-Ordinal @($testProjects.Keys))[0] -replace '\.Tests$', ''
        $given = @($Sources.Apps | Where-Object { $_.Project -ieq $first } | ForEach-Object { $_.Name })
        $label = if ($given.Count -gt 0) { $given[0] } else { 'axKit' }
        $ready = ".\test.ps1 $label"
        if ($testProjects.Count -gt 1) {
            # Several projects: test.ps1 takes one a run, the commit step all of them.
            $ready = '.\tools\commit.ps1 ... -Test ' + ((Sort-Ordinal @($testProjects.Keys) | ForEach-Object { $_ -replace '\.Tests$', '' }) -join ', ')
        }
        elseif ($words.Count -gt 0) { $ready += ' -Class ' + ((@(Sort-Ordinal $words) | Select-Object -First 12) -join ', ') }
        Add-Line $tests $ready
    }

    # 5a. The slow classes that hold the files (by name, or for a file of src by its type): a plain test.ps1 run leaves
    # them out, so each is named with the line that runs it. 5b. The other classes that name a file by name, in a test
    # project the run above does not take (a ratchet list of another project, a script test of a tool).
    $slowOf = @{}
    $namedOf = @{}
    foreach ($class in @(@($hits.Keys) + @($byName))) {
        if (-not $classProject.ContainsKey($class)) { continue }
        $project = $classProject[$class]
        if ($classSlow.ContainsKey($class)) {
            if (-not $slowOf.ContainsKey($project)) { $slowOf[$project] = @() }
            if ($slowOf[$project] -notcontains $class) { $slowOf[$project] += $class }
        } elseif ($byName.Contains($class) -and -not $testProjects.ContainsKey($project)) {
            if (-not $namedOf.ContainsKey($project)) { $namedOf[$project] = @() }
            if ($namedOf[$project] -notcontains $class) { $namedOf[$project] += $class }
        }
    }
    foreach ($project in Sort-Ordinal @($slowOf.Keys)) {
        foreach ($class in Sort-Ordinal $slowOf[$project]) { Add-Line $slowPart "class $class ($project)" }
    }
    # The classes of another project that only name the file are run by GitHub's build at the push (the record of
    # 2026-12-29): counted here, never named; one that runs the changed script or walks every file of the folder stays on
    # a run line below.
    $tops = @{}
    foreach ($file in $Files) {
        $top = $file.Split('\')[0]
        if ($top -eq 'src' -or $top -eq 'tests') { $tops[$top] = $true }
    }

    # The classes that run a changed script under tools, among those that name it: their lines come first.
    $runners = @{}
    foreach ($file in $Files) {
        if ($file -notlike 'tools\*.ps1') { continue }
        $script = (Split-Path -Leaf $file).ToLowerInvariant()
        if (-not $ranBy.ContainsKey($script)) { continue }
        foreach ($class in @(Get-ClassesNaming $file)) {
            if ($ranBy[$script].ContainsKey($class)) { $runners[$class] = $true }
        }
    }
    $runsOf = @{}
    foreach ($class in @($runners.Keys)) {
        $project = $classProject[$class]
        $runsOf[$project] = @($runsOf[$project]) + $class | Where-Object { $_ }
    }
    foreach ($project in Sort-Ordinal @($runsOf.Keys)) { Add-Line $runsPart (Get-ClassRunLine $project @($runsOf[$project])) }
    # Every other class named above, one line a project.
    $othersOf = @{}
    $onlyNamed = 0
    foreach ($project in @($slowOf.Keys)) {
        foreach ($class in $slowOf[$project]) {
            if ($runners.ContainsKey($class)) { continue }
            $othersOf[$project] = @(@($othersOf[$project]) + $class | Where-Object { $_ })
        }
    }
    foreach ($project in @($namedOf.Keys)) {
        foreach ($class in $namedOf[$project]) {
            if ($runners.ContainsKey($class)) { continue }
            # A class that also walks every file of the folder is run, as the part below says.
            if (@($classReads[$class] | Where-Object { $_ -and $tops.ContainsKey($_) }).Count -gt 0) { continue }
            $onlyNamed++
        }
    }
    if ($onlyNamed -gt 0) { Add-Line $namedPart "$onlyNamed class(es) of other test projects only name it: GitHub's build runs them at the push" }
    foreach ($project in Sort-Ordinal @($othersOf.Keys)) { Add-Line $everyPart (Get-ClassRunLine $project $othersOf[$project]) }

    # 5c. The classes that read every file of the top folder a file is in (src or tests), in a test project the run
    # above does not take, those already named in 5a or 5b aside: one line a project with their names, and in the part
    # "Reads every file" the line that runs them. For axKit's own tests the line is the whole project, which reads the repository in about a minute
    # (commit.ps1 runs it first whenever tests run), and its slow readers by -Class; for another project, -Class.
    $readOf = @{}
    $readTops = @{}
    foreach ($class in @($classReads.Keys)) {
        if (-not $classProject.ContainsKey($class)) { continue }
        $project = $classProject[$class]
        if ($testProjects.ContainsKey($project)) { continue }
        if ($slowOf.ContainsKey($project) -and $slowOf[$project] -contains $class) { continue }
        $read = @($classReads[$class] | Where-Object { $tops.ContainsKey($_) })
        if ($read.Count -eq 0) { continue }
        if (-not $readOf.ContainsKey($project)) { $readOf[$project] = @(); $readTops[$project] = @() }
        $readOf[$project] += $class
        foreach ($one in $read) { if ($readTops[$project] -notcontains $one) { $readTops[$project] += $one } }
    }
    foreach ($project in Sort-Ordinal @($readOf.Keys)) {
        $names = @(Sort-Ordinal $readOf[$project])
        $where = (@(Sort-Ordinal $readTops[$project]) | ForEach-Object { "under $_" }) -join ' and '
        Add-Line $readPart ("the classes of $project that read every file ${where} ($($names.Count)): " + ($names -join ', '))
        if ($project -eq 'AxKit.Tests') {
            Add-Line $everyPart '.\test.ps1 AxKit'
            $slowNames = @($names | Where-Object { $classSlow.ContainsKey($_) })
            if ($slowNames.Count -gt 0) { Add-Line $everyPart (Get-ClassRunLine $project $slowNames) }
        } else {
            Add-Line $everyPart (Get-ClassRunLine $project $names)
        }
    }

    # 6. Window scripts
    $apps = @($reachedAll.Values)
    if ($apps.Count -gt 6) { Add-Line $scripts 'a window pass of every app is owed: .\tools\window-passes.ps1 -Run' }
    else {
        foreach ($app in Sort-Ordinal $apps { $_.Name }) {
            if (Test-Path -LiteralPath (Join-Path $root "tests\scripts\$($app.Name)")) { Add-Line $scripts ".\tools\run-scripts.ps1 tests\scripts\$($app.Name)" }
        }
        # The scripts only NVDA can hear (tests\nvda-scripts, named after their app) are owed a pass with NVDA.
        $nvdaFolder = Join-Path $root 'tests\nvda-scripts'
        if (Test-Path -LiteralPath $nvdaFolder) {
            foreach ($app in Sort-Ordinal $apps { $_.Name }) {
                $heard = @(Get-ChildItem -LiteralPath $nvdaFolder -File -Filter "$($app.Name)-*.txt" | ForEach-Object { $_.Name })
                foreach ($name in Sort-Ordinal $heard) { Add-Line $scripts "owed a pass with NVDA (.\nvda-pass.ps1 $($app.Name)): tests\nvda-scripts\$name" }
            }
        }
    }

    # 8. Open items
    Read-OpenItems
    if ($null -ne $openItems) {
        # Each file's name once, not once for every item (measured 2026-12-20: most of -Check's time once the list was
        # read once).
        $leaves = @(foreach ($file in $Files) { Split-Path -Leaf $file })
        foreach ($item in $openItems) {
            if ($items.Count -ge 10) { break }
            $haystack = ([string]$item.Title + "`n" + $item.Where).Replace('/', '\')
            # A file's path ends with its name, so a text that holds the path holds the name: the name alone is searched.
            foreach ($leaf in $leaves) {
                if ($haystack.IndexOf($leaf, [StringComparison]::OrdinalIgnoreCase) -ge 0) {
                    Add-Line $items ([string]$item.Title)
                    break
                }
            }
        }
    }

    return @(
        [pscustomobject]@{ Title = 'Belongs to'; Lines = @($belongs.Keys) },
        [pscustomobject]@{ Title = 'Security rules here'; Lines = @($rules.Keys) },
        [pscustomobject]@{ Title = 'Data written here'; Lines = @($data.Keys) },
        [pscustomobject]@{ Title = 'Outside calls here'; Lines = @($calls.Keys) },
        [pscustomobject]@{ Title = 'Tests to run'; Lines = @($tests.Keys) },
        [pscustomobject]@{ Title = 'Runs it'; Lines = @($runsPart.Keys) },
        [pscustomobject]@{ Title = 'Reads every file'; Lines = @($everyPart.Keys) },
        [pscustomobject]@{ Title = 'Slow classes that hold it (a plain test.ps1 leaves them out)'; Lines = @($slowPart.Keys) },
        [pscustomobject]@{ Title = 'Classes that only name it, in a project not run above (a ratchet list, a text of the file)'; Lines = @($namedPart.Keys) },
        [pscustomobject]@{ Title = 'Classes that read every file of its folder, in a project not run above (a ratchet over all the code, a check of words, notes or tests)'; Lines = @($readPart.Keys) },
        [pscustomobject]@{ Title = 'Window scripts owed'; Lines = @($scripts.Keys) },
        [pscustomobject]@{ Title = 'Documents'; Lines = @($docs.Keys) },
        [pscustomobject]@{ Title = 'Open items that name it'; Lines = @($items.Keys) }
    )
}

if ($Check) {
    $failed = 0
    $sources = $null
    try { $sources = Get-Sources } catch { Write-Host "The sources cannot be read: $($_.Exception.Message)"; $failed++ }
    $count = 0
    Get-AbsentLine | ForEach-Object { Write-Host $_ }
    if ($sources) {
        $folders = @(if (Test-Path -LiteralPath (Join-Path $root 'src')) { Get-ChildItem -LiteralPath (Join-Path $root 'src') -Directory })
        if ($folders.Count -eq 0) { Write-Host 'src has no project folder: nothing was looked at.'; $failed++ }
        foreach ($folder in $folders) {
            try {
                $files = @(Get-FilesOf "src\$($folder.Name)")
                $null = Get-Page $sources $files
                $count++
            } catch { Write-Host "src\$($folder.Name): $($_.Exception.Message)"; $failed++ }
        }
    }
    if ($failed -gt 0) { exit 1 }
    Write-Host "The page of what a change touches can be printed for $count project folders."
    exit 0
}

$sourceSet = Get-Sources
Get-AbsentLine
$all = @()
if ($Changed) {
    $all = @(Get-ChangedFiles)
    if ($all.Count -eq 0) { Write-Output 'No file differs from origin/main.'; exit 0 }
} else {
    if ($Target.Count -eq 0) { Write-Output 'Name a file, a folder or an app, or use -Changed.'; exit 1 }
    $missing = @()
    $answered = 0
    foreach ($word in $Target) {
        $relative = Resolve-Path-Name $word
        if ($null -ne $relative) { $all += @(Get-FilesOf $relative); $answered++; continue }
        # A file the last commit has and the tree no longer has (a commit that takes a file out names it,
        # tools\commit.ps1) is passed over, as -Changed passes it over: nothing of it is left to touch anything.
        $gone = ([string]$word).Trim().Replace('\', '/')
        $ErrorActionPreference = 'Continue'
        $tracked = @(& git -C $root ls-tree -r --name-only HEAD -- $gone 2>$null)
        $ErrorActionPreference = 'Stop'
        if ($tracked.Count -gt 0) { continue }
        $apps = @(Find-App $sourceSet $word)
        if ($apps.Count -eq 0) {
            # A path still to be made: a word with a separator or an extension that nothing on disk answers to.
            if ($word -match '[\\/]|\.\w+$' -and -not (Test-Path -LiteralPath $word)) { $missing += $word; continue }
            Write-Output "'$word' is neither a path that exists nor an app."; exit 1
        }
        $ofApp = @("src\$($apps[0].Project)", "src\$($apps[0].Project).Core" | Where-Object { Test-Path -LiteralPath (Join-Path $root $_) })
        if ($ofApp.Count -eq 0) { Write-Output "$($apps[0].Name) has no folder in src: nothing of it is there to touch."; exit 1 }
        foreach ($folder in $ofApp) { $all += @(Get-FilesOf $folder) }
        $answered++
    }
    if ($missing.Count -gt 0) {
        if ($answered -eq 0) { Write-Output "'$($missing[0])' is neither a path that exists nor an app."; exit 1 }
        foreach ($word in $missing) { Write-Output "New, not on disk yet: $word; what it reaches is named once it exists" }
    }
}
$all = @($all | Select-Object -Unique)
foreach ($part in Get-Page $sourceSet $all) {
    if ($part.Lines.Count -eq 0) { continue }
    Write-Output ($part.Title + ':')
    foreach ($line in $part.Lines) { Write-Output "  $line" }
}
exit 0
