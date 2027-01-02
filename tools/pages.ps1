<#
.SYNOPSIS
  Writes every generated page again, in one run; or, with -Check, runs every quick check of the repository at once:
  the pages, the sources of the pages that are printed and never written, the documents' menu paths, the record of
  the outside programs, the scripts' rules, the packages and the record of the planted faults.

.DESCRIPTION
  A change to a script, a command, a key or a document often makes several pages stale at once (the workflow pages,
  the apps page, the families page, a guide's Menus section). Each page's own script writes it; this runs them all, so
  that one command brings every page up to date before a commit. The scripts that print their page and write none
  (owed, components, map, process, rules, toolbox, touches, measure, inventory, files-of-6, decisions, chain) run with -Check in both modes, and so does doc-menus. Each script prints its own line. Exit
  code 0 when every script ran, 1 when one failed.

  -Check writes nothing. It is the one list of the quick checks: tools\push-check.ps1 runs it at every push and
  build.yml on GitHub, so that every stale page and every broken rule is named in one run, before anything leaves the
  computer; by hand it runs at any time. Each failure keeps its own lines, and the last line says what to do for each
  kind: a stale page is written again by this script without -Check; the source of a printed page, a menu path a
  document names, the record of the outside programs and the scripts are corrected as their lines say. Exit code 0
  when every check passed, 1 otherwise.

  The scripts run side by side, as many at once as the computer has processors, each in a runspace of this process;
  each one's lines are printed whole, in the order of the lists below, as soon as it and every script before it have
  ended, so that a run prints what it printed when they ran one after the other (measured 2026-12-20: one after the
  other they took three minutes and more). What must come first waits: without -Check, apps-page (which lists each
  app's documents) and doc-menus (which reads every document) wait for every page to be written, and benchmark (which
  reads the counts) for graph-check; nothing waits under
  -Check, which writes nothing. Without -Check, a script that stops with an error stops this run with that error after
  the lines of the scripts before it. Under -Check the run goes on, and the last lines name every script that stopped.

  Each part of a check run has a row of what it looks at, $looksAt. Where one of those files is not there, or one of
  those folders holds no file (bin and obj aside), the part is
  not run, since it would fail without a reason or pass over nothing: the run says what is missing and fails. Only a part
  with a row in $rests, which says the step that brings it back, does not fail then; it is said to rest, in its place
  and in the last line. A part whose files are all there is run, whatever $rests says. A part with no row fails.

  The runner of the automated checks, which workflows, graph-check, api-page and taxonomy start, is built once for the whole run and
  kept under %TEMP%\axkit-pages-runner by what it is built from: every file of its project and of the projects it
  references (their bin and obj aside), each file outside them that one of them names (the pages and guides that
  AxKit.Core embeds), and the build's own files of the repository (Directory.Build.*, global.json, nuget.config). A run
  whose sources are those of a runner kept there uses it and builds nothing; the build, when there is one, runs alone
  before the scripts, as it always did, since some of them read the folders it writes. The eight runners used last are
  kept. When the sources cannot be read so, the runner is built for this run alone and removed at its end, as before.

  -Written runs nothing and builds nothing: it prints the files the page scripts write whole, one a line, from the
  repository's top with forward slashes, "*" standing for any name within one folder. It is the one list of the
  generated pages: tools\touches.ps1 (-Changed passes them over) and tools\doc-menus.ps1 (reads no generated page)
  ask it, in place of lists of their own that drifted (2026-12-21: one lacked the workflow pages, data-flows.md and
  goal-counts.json, the other named three pages that are no longer written). guide-menus writes a section of each
  user guide, a file kept by hand, and the files a run of the windows writes (window-commands.json,
  workflow-graph.json) are no page of these scripts, so neither is on the list. PagesScriptTests holds the list to the
  pages on disk: every pattern names a file, and every page that says it is written by one of these scripts is named.

  -Parts runs nothing and builds nothing: it prints the parts of the run, one a line in the order their lines are
  printed, each the name of its script and its kind ("page", a page script; "printed", a script that prints its page
  and writes none; "other", another check), those of a write run, or with -Check those of a check run, each then with
  the files it looks at. PagesScriptTests
  makes its stand-in scripts from it and reckons from it what it expects, in place of a copy of the lists (2026-12-22:
  when api-page joined the list, three of its tests failed on GitHub's build alone until the copy was typed again).

  The script stays ASCII (Windows PowerShell 5.1 reads it as ANSI).

.EXAMPLE
  .\tools\pages.ps1          write every page
  .\tools\pages.ps1 -Check   every quick check, every failure named
  .\tools\pages.ps1 -Written the files the page scripts write
  .\tools\pages.ps1 -Parts -Check   the parts of a check run, in the order they are printed

.ROLE
  Group: check
  For: builder, coordinator, writer
  Example: .\tools\pages.ps1 -Check
#>
[CmdletBinding()]
param([switch]$Check, [switch]$Written, [switch]$Parts)

$ErrorActionPreference = 'Continue'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $here
. (Join-Path $here 'ordinal.ps1')

# The page scripts, each of which writes its page (graph-check its baseline, goal-counts.json), or with -Check says
# whether it is current. workflows.ps1 writes the key map and the families page as well, so a write run leaves those
# two to it and writes each once; -Check runs every script of the list, those two among them. data-flows writes a
# page in each app's documents folder, which apps-page lists, so apps-page waits for the pages to be written.
$pages = 'outside-calls', 'data-flows', 'workflows', 'apps-page', 'cases', 'key-map', 'families', 'sounds-page', 'graph-check', 'guide-menus', 'data-flow', 'data-map', 'security', 'security-concerns', 'benchmark', 'api-page', 'capabilities', 'trust', 'taxonomy', 'roles-page', 'Core\core-graph'
$writtenByWorkflows = 'key-map', 'families'

# The scripts that print their page and write none: in both modes they run with -Check, which holds the page's
# sources (the owed entries, components.json, the workflow graph, the development procedure process.json, the rules
# and what holds them, rules.json, the scripts' own headers for the page of the standing tools, the register of
# decisions spec\decisions.json, the chain from a decision to its check).
$printed = 'owed', 'components', 'map', 'process', 'rules', 'toolbox', 'touches', 'measure', 'inventory', 'files-of-6', 'decisions', 'chain'

# The files each page script writes whole (the header says what -Written does with them): by the script's name, each
# path from the repository's top, "*" any name within one folder.
$writtenFiles = [ordered]@{
    'outside-calls' = @('docs/axKit/outside-calls.md')
    'data-flows' = @('docs/axKit/data-flows.md', 'docs/*/data-flow.md')
    'workflows' = @('docs/axKit/workflows.md', 'docs/axKit/workflows/*.md', 'docs/axKit/window-commands.md')
    'apps-page' = @('docs/axKit/apps.md')
    'cases' = @('docs/axKit/cases.md')
    'key-map' = @('docs/axKit/key-map.md', 'docs/axKit/key-groups.md')
    'families' = @('docs/axKit/families.md')
    'sounds-page' = @('docs/axKit/sounds.md')
    'graph-check' = @('docs/axKit/goal-counts.json')
    'data-flow' = @('docs/axChatLocal/data-flow.md')
    'data-map' = @('docs/axKit/data-map.md')
    'security' = @('docs/axKit/security.md')
    'security-concerns' = @('docs/axKit/security-concerns.md')
    'benchmark' = @('docs/why/benchmark.json', 'docs/why/benchmark.md')
    'api-page' = @('docs/axKit/api.md')
    'capabilities' = @('docs/axKit/capabilities.md', 'docs/axKit/capabilities/*.md')
    'trust' = @('docs/axKit/trust.md')
    'taxonomy' = @('docs/why/goals.md')
    'roles-page' = @('docs/axKit/roles.md')
    'Core\core-graph' = @('docs/axKit/core-graph.md', 'docs/axKit/suite.md')
}
if ($Written) {
    foreach ($path in @(Sort-Ordinal @($writtenFiles.Values | ForEach-Object { $_ } | Select-Object -Unique))) { Write-Output $path }
    exit 0
}

# The parts of the run, in the order their lines are printed: the script, its options, what it is (a page, a printed
# page, another check) and the parts it waits for. The runner's folder joins the options of the parts that use it once
# it is built, below.
$runParts = New-Object System.Collections.Generic.List[object]
function Add-Part([string]$Name, [string]$Kind, [bool]$WithCheck, [string[]]$After) {
    $with = @{}
    if ($WithCheck) { $with['Check'] = $true }
    $runParts.Add([pscustomobject]@{ Name = $Name; Kind = $Kind; With = $with; After = @($After | Where-Object { $_ }) })
}
if (-not $Check) {
    $writers = @($pages | Where-Object { $writtenByWorkflows -notcontains $_ })
    # benchmark reads goal-counts.json, which graph-check writes.
    foreach ($page in $writers) { Add-Part $page 'page' $false @(if ($page -eq 'apps-page') { $writers | Where-Object { $_ -ne 'apps-page' } } elseif ($page -eq 'benchmark') { 'graph-check' }) }
    foreach ($name in $printed) { Add-Part $name 'printed' $true @() }
    # doc-menus only checks: the documents' menu paths are written by hand and checked against the windows.
    Add-Part 'doc-menus' 'other' $true $writers
} else {
    # core-graph, which writes the page of the core, the page of the apps and their rows in map.json, holds the whole core under -Check: a check of its own, below.
    foreach ($page in @($pages | Where-Object { $_ -ne 'Core\core-graph' })) { Add-Part $page 'page' $true @() }
    foreach ($name in $printed) { Add-Part $name 'printed' $true @() }
    # doc-menus: the menu paths the documents name; upstream: the record of the outside programs' verified versions,
    # only that it is well formed (the installed versions are compared by tools\upstream.ps1 alone, never here, since
    # CI's computer has other versions); script-lint: the scripts' rules; packages: the test projects' lock files
    # against the allowed list (the hard blocks, working-process.md section 3); planted-faults: the record of the
    # planted faults against the map of the rules, every holder with its entry (the faults themselves run at a release).
    foreach ($name in 'doc-menus', 'upstream', 'script-lint', 'packages', 'planted-faults', 'Core\core-graph') { Add-Part $name 'other' $true @() }
}

# What each part of a check run looks at, and the parts that rest while it is gone (the header says both). Under the
# tables of the old windows stands a file of their code too: the tables can outlive the windows they describe.
$windows = 'src/AxKit.Forms/AxKitForm.cs'
$commands = 'docs/axKit/window-commands.json'
$looksAt = @{
    'outside-calls' = @('src'); 'data-flows' = @('docs/axKit/data-flows.json', 'docs/axKit/data-map.json')
    'workflows' = @('tests/scripts'); 'apps-page' = @('src/AxKit.Core/Dispatch.cs'); 'cases' = @('docs/axKit/cases.json', $windows)
    'key-map' = @($commands, $windows); 'families' = @('docs/axKit/families.json', $commands, $windows); 'sounds-page' = @('docs/axKit/families.json', $commands, $windows)
    'graph-check' = @('docs/axKit/workflow-graph.json', $windows); 'guide-menus' = @($commands, $windows)
    'data-flow' = @('docs/axChatLocal/data-flow.json'); 'data-map' = @('docs/axKit/data-map.json', $windows)
    'security' = @('docs/axKit/security.json'); 'security-concerns' = @('docs/axKit/security-concerns.json', $windows)
    'benchmark' = @('docs/why/benchmark.json', $windows); 'api-page' = @($commands, $windows)
    'capabilities' = @('docs/axKit/capabilities.json', $commands, $windows); 'trust' = @('docs/axKit/trust.json', $windows)
    'taxonomy' = @('tests/scripts'); 'roles-page' = @('docs/axKit/roles.json'); 'owed' = @('docs/axKit/owed.json')
    'components' = @('docs/axKit/components.json', $windows); 'map' = @('docs/axKit/workflow-graph.json', $windows)
    'process' = @('docs/axKit/process.json'); 'rules' = @('docs/axKit/rules.json'); 'toolbox' = @('tools'); 'touches' = @('src')
    'measure' = @('docs/axKit/measurements.json'); 'inventory' = @($windows); 'files-of-6' = @('docs/axKit/files-of-6.json')
    'chain' = @('spec/decisions.json', 'docs/axKit/process.json', 'docs/axKit/rules.json', 'docs/axKit/security.json', 'docs/axKit/roles.json', 'tools/hooks/claude-guard.json', 'tests')
    'Core\core-graph' = @('tools/Core/kinds.json', 'tools/Core/laws.json', 'spec/decisions.json', 'map.json')
    'decisions' = @('spec/decisions.json'); 'doc-menus' = @($commands, $windows); 'upstream' = @('docs/axKit/upstream.json')
    'script-lint' = @('tools'); 'packages' = @('tests/packages-allowed.json'); 'planted-faults' = @('docs/axKit/planted-faults.json')
}
# A row: 'cases' = 'step 5, with the rows of refusals'.
$rests = @{}

# -Parts: the parts of the run, one a line in the order their lines are printed, each its script's name and its kind
# (the header says what it is for).
if ($Parts) {
    foreach ($part in $runParts) { Write-Output ((@($part.Name, $part.Kind) + @(if ($Check) { $looksAt[$part.Name] })) -join ' ') }
    exit 0
}

# The page scripts that start the runner of the automated checks are handed one runner, built here once for the
# whole run (-BuiltRunnerFolder); each builds its own when run alone, and does so here too when this build fails.
$usesRunner = 'workflows', 'graph-check', 'api-page', 'taxonomy'
$runnerProject = Join-Path $here 'AxAutomate\AxAutomate.Runner.csproj'

# The files the runner's build reads, as the project files name them (the header says which); $null when a project
# names its files in a way this does not follow (a "**" or a property), and the runner is then built for the run.
function Get-RunnerSources([string]$Project) {
    $found = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    $seen = @{}
    $waiting = New-Object System.Collections.Generic.Queue[string]
    $waiting.Enqueue([IO.Path]::GetFullPath($Project))
    while ($waiting.Count -gt 0) {
        $projectFile = $waiting.Dequeue()
        if ($seen.ContainsKey($projectFile)) { continue }
        $seen[$projectFile] = $true
        if (-not (Test-Path -LiteralPath $projectFile -PathType Leaf)) { return $null }
        $folder = Split-Path -Parent $projectFile
        # Every file of the project's folder but its build output.
        $folders = New-Object System.Collections.Generic.Stack[string]
        $folders.Push($folder)
        while ($folders.Count -gt 0) {
            $current = $folders.Pop()
            foreach ($file in [IO.Directory]::GetFiles($current)) { [void]$found.Add($file) }
            foreach ($inner in [IO.Directory]::GetDirectories($current)) {
                if ($current -eq $folder -and ((Split-Path -Leaf $inner) -in 'bin', 'obj')) { continue }
                $folders.Push($inner)
            }
        }
        # The files and projects it names outside its folder.
        $xml = New-Object System.Xml.XmlDocument
        $xml.Load($projectFile)
        if ($xml.DocumentElement.NamespaceURI) { return $null }
        foreach ($node in @($xml.SelectNodes('//*[@Include or @Update or @Project]'))) {
            foreach ($attribute in 'Include', 'Update', 'Project') {
                $value = $node.GetAttribute($attribute)
                if (-not $value) { continue }
                foreach ($one in $value.Split(';')) {
                    $name = $one.Trim()
                    if (-not $name) { continue }
                    if ($name.Contains('$(') -or $name.Contains('**') -or $name.Contains('@(')) { return $null }
                    # A name with a wildcard is a folder and a pattern of names in it ("../../docs/axKit/workflows/*.md").
                    $pattern = $null
                    if ($name.Contains('*') -or $name.Contains('?')) {
                        $cut = $name.Replace('/', '\').LastIndexOf('\')
                        $pattern = $name.Substring($cut + 1)
                        $inFolder = if ($cut -ge 0) { $name.Substring(0, $cut) } else { '.' }
                        if ($inFolder.Contains('*') -or $inFolder.Contains('?')) { return $null }
                        $full = [IO.Path]::GetFullPath((Join-Path $folder $inFolder))
                    } else {
                        $full = [IO.Path]::GetFullPath((Join-Path $folder $name))
                    }
                    if ($node.LocalName -eq 'ProjectReference') { if ($pattern) { return $null }; $waiting.Enqueue($full); continue }
                    if (($full + '\').StartsWith($folder + '\', [StringComparison]::OrdinalIgnoreCase)) { continue }
                    if ($pattern) {
                        if (Test-Path -LiteralPath $full) {
                            foreach ($file in [IO.Directory]::GetFiles($full, $pattern)) { [void]$found.Add($file) }
                        }
                    } elseif (Test-Path -LiteralPath $full -PathType Leaf) {
                        [void]$found.Add($full)
                    }
                }
            }
        }
        # The build's own files, in the project's folder and every folder above it up to the repository's top.
        for ($up = $folder; $up -and $up.Length -ge $root.Length; $up = Split-Path -Parent $up) {
            foreach ($own in 'Directory.Build.props', 'Directory.Build.targets', 'Directory.Build.rsp', 'Directory.Packages.props', 'global.json', 'nuget.config') {
                $file = Join-Path $up $own
                if (Test-Path -LiteralPath $file -PathType Leaf) { [void]$found.Add($file) }
            }
        }
    }
    return , @($found)
}

# The name of a runner built from these files: a hash of every file's path from the repository's top and content.
function Get-RunnerKey([string[]]$Files) {
    $hash = [Security.Cryptography.SHA256]::Create()
    $list = [string[]]@($Files | ForEach-Object { $_.Substring($root.Length + 1).ToLowerInvariant() + '|' + $_ })
    [Array]::Sort($list, [StringComparer]::Ordinal)
    $text = New-Object System.Text.StringBuilder
    foreach ($entry in $list) {
        $bar = $entry.IndexOf('|')
        $content = $hash.ComputeHash([IO.File]::ReadAllBytes($entry.Substring($bar + 1)))
        [void]$text.Append($entry.Substring(0, $bar)).Append(' ').Append([BitConverter]::ToString($content)).Append("`n")
    }
    $whole = $hash.ComputeHash([Text.Encoding]::UTF8.GetBytes($text.ToString()))
    return ([BitConverter]::ToString($whole).Replace('-', '').Substring(0, 32).ToLowerInvariant())
}

$keptRunners = Join-Path ([IO.Path]::GetTempPath()) 'axkit-pages-runner'
$runnerFolder = $null
$removeRunner = $false
$runnerKey = $null
try {
    $sources = Get-RunnerSources $runnerProject
    if ($null -ne $sources) { $runnerKey = Get-RunnerKey $sources }
} catch { $runnerKey = $null }

if ($runnerKey) {
    $kept = Join-Path $keptRunners $runnerKey
    if (Test-Path -LiteralPath (Join-Path $kept 'AxAutomate.exe')) {
        $runnerFolder = $kept
    } else {
        # Built into a folder of this run's own, then moved into place whole, so that a kept runner is never one half
        # built; a run beside this one that moved its own first is used instead.
        [void][IO.Directory]::CreateDirectory($keptRunners)
        $building = Join-Path $keptRunners ('build-' + $PID + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
        & dotnet build $runnerProject -c Release -v q -nologo -o $building | Out-Null
        $built = ($LASTEXITCODE -eq 0) -and (Test-Path -LiteralPath (Join-Path $building 'AxAutomate.exe'))
        dotnet build-server shutdown | Out-Null
        if ($built) {
            try { [IO.Directory]::Move($building, $kept) } catch { }
            if (Test-Path -LiteralPath (Join-Path $kept 'AxAutomate.exe')) { $runnerFolder = $kept }
            else { $runnerFolder = $building; $removeRunner = $true }
        }
        if ((Test-Path -LiteralPath $building) -and $runnerFolder -ne $building) { Remove-Item -LiteralPath $building -Recurse -Force -ErrorAction SilentlyContinue }
    }
    if ($runnerFolder -eq $kept) {
        # The eight runners used last stay; an older one goes, unless a run still uses it (a folder whose program
        # runs cannot be moved, and is left), and so do the build folders of runs that ended.
        try { [IO.Directory]::SetLastWriteTimeUtc($kept, [DateTime]::UtcNow) } catch { }
        $byUse = @(Sort-Ordinal @(Get-ChildItem -LiteralPath $keptRunners -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '^[0-9a-f]{32}$' }) {
            '{0:D20}' -f $_.LastWriteTimeUtc.Ticks })
        $older = @(if ($byUse.Count -gt 8) { $byUse[0..($byUse.Count - 9)] })
        $leftBehind = @(Get-ChildItem -LiteralPath $keptRunners -Directory -ErrorAction SilentlyContinue | Where-Object {
            ($_.Name -match '^build-(\d+)-' -and [int]$Matches[1] -ne $PID -and -not (Get-Process -Id ([int]$Matches[1]) -ErrorAction SilentlyContinue)) -or $_.Name -like 'gone-*' })
        foreach ($folder in @($older) + @($leftBehind)) {
            $gone = $folder.FullName
            if ($folder.Name -notlike 'gone-*') {
                $gone = Join-Path $keptRunners ('gone-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
                try { [IO.Directory]::Move($folder.FullName, $gone) } catch { continue }
            }
            Remove-Item -LiteralPath $gone -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
} else {
    . (Join-Path $here 'run-folder.ps1')
    $runnerFolder = Get-RunFolder $root 'axkit-reference-runner'
    & dotnet build $runnerProject -c Release -v q -nologo -o $runnerFolder | Out-Null
    if (($LASTEXITCODE -ne 0) -or -not (Test-Path -LiteralPath (Join-Path $runnerFolder 'AxAutomate.exe'))) { Remove-Item -LiteralPath $runnerFolder -Recurse -Force -ErrorAction SilentlyContinue; $runnerFolder = $null }
    else { $removeRunner = $true }
    dotnet build-server shutdown | Out-Null
}
if ($runnerFolder) {
    foreach ($part in $runParts) { if ($usesRunner -contains $part.Name) { $part.With['BuiltRunnerFolder'] = $runnerFolder } }
}

# Each part in a runspace of its own: every stream merged into its output in the order written, then its exit code,
# or the error that stopped it.
$partScript = {
    param([string]$Path, [hashtable]$With)
    $global:LASTEXITCODE = 0
    try { & $Path @With *>&1 } catch { [pscustomobject]@{ PagesPartStopped = $_ } }
    [pscustomobject]@{ PagesPartExit = $global:LASTEXITCODE }
}.ToString()

# The lines of a part, written as the part wrote them: a host line as a host line, an error as an error, any other
# output as output (called as a statement, so that its output is this script's). The part's exit code goes to
# $partExit, the error that stopped it to $partStopped.
$partExit = 0
$partStopped = $null
function Write-PartOutput($Records) {
    $script:partExit = 0
    $script:partStopped = $null
    foreach ($record in $Records) {
        if ($null -eq $record) { continue }
        $item = $record.PSObject.BaseObject
        if ($null -ne $record.PSObject.Properties['PagesPartExit']) { $script:partExit = $record.PagesPartExit; continue }
        if ($null -ne $record.PSObject.Properties['PagesPartStopped']) { $script:partStopped = $record.PagesPartStopped; continue }
        if ($item -is [System.Management.Automation.InformationRecord]) {
            $message = $item.MessageData
            if ($message -is [System.Management.Automation.HostInformationMessage]) {
                $hostWith = @{ Object = $message.Message; NoNewline = [bool]$message.NoNewLine }
                if ($null -ne $message.ForegroundColor) { $hostWith['ForegroundColor'] = $message.ForegroundColor }
                if ($null -ne $message.BackgroundColor) { $hostWith['BackgroundColor'] = $message.BackgroundColor }
                Write-Host @hostWith
            } else {
                Write-Information -MessageData $message -Tags $item.Tags
            }
        } elseif ($item -is [System.Management.Automation.ErrorRecord]) {
            Write-Error -ErrorRecord $item
        } elseif ($item -is [System.Management.Automation.WarningRecord]) {
            Write-Warning $item.Message
        } elseif ($item -is [System.Management.Automation.VerboseRecord]) {
            Write-Verbose $item.Message
        } elseif ($item -is [System.Management.Automation.DebugRecord]) {
            Write-Debug $item.Message
        } else {
            Write-Output $record
        }
    }
}

$session = [System.Management.Automation.Runspaces.InitialSessionState]::CreateDefault()
if ($null -ne $session.PSObject.Properties['ExecutionPolicy']) { try { $session.ExecutionPolicy = Get-ExecutionPolicy } catch { } }
$pool = [System.Management.Automation.Runspaces.RunspaceFactory]::CreateRunspacePool($session)
[void]$pool.SetMinRunspaces(1)
[void]$pool.SetMaxRunspaces([Math]::Max(1, [Environment]::ProcessorCount))
$pool.Open()

$failed = $false
$stalePages = New-Object System.Collections.Generic.List[string]
$other = New-Object System.Collections.Generic.List[string]
$fixes = @{
    'doc-menus' = 'correct the menu paths in the documents its lines name'
    'upstream' = 'correct docs\axKit\upstream.json as its lines say'
    'script-lint' = 'correct the scripts as its lines say'
    'packages' = 'put back a lock file nobody meant to change, or take a wanted update in with tools\packages.ps1 -Write'
    'planted-faults' = 'write the entry its lines name in docs\axKit\planted-faults.json, or correct the one they name'
    'Core\core-graph' = 'correct what its lines name, or write it into tools\Core\waiting.json with a reason of its own; where only a page or map.json is named, run tools\pages.ps1'
}
# The order the parts start in: those that took longest when measured (2026-12-20) first, so that the run is not left
# waiting on one that started last; the rest in the list's order. Only the start differs: the lines keep the list's.
$longest = 'touches', 'Core\core-graph', 'workflows', 'graph-check', 'families', 'components', 'key-map', 'outside-calls'
$startOrder = New-Object System.Collections.Generic.List[int]
foreach ($name in $longest) {
    for ($index = 0; $index -lt $runParts.Count; $index++) { if ($runParts[$index].Name -eq $name) { $startOrder.Add($index) } }
}
for ($index = 0; $index -lt $runParts.Count; $index++) { if ($longest -notcontains $runParts[$index].Name) { $startOrder.Add($index) } }
$running = @{}
$ended = @{}
$endedNames = @{}
$next = 0
$stopped = $null
# The parts of a check run that have nothing to look at, by their place in the list: why. They are not run.
$nothing = @{}
# Why a path of $looksAt gives nothing to look at, or nothing when it does: it is not there, or is a folder with no file.
function Get-Missing([string]$Path) {
    $full = Join-Path $root $Path
    if (-not (Test-Path -LiteralPath $full)) { return "$Path is not there" }
    if (-not (Test-Path -LiteralPath $full -PathType Container)) { return }
    $waiting = New-Object System.Collections.Generic.Stack[string]
    $waiting.Push($full)
    while ($waiting.Count -gt 0) {
        $folder = $waiting.Pop()
        if ([IO.Directory]::GetFiles($folder).Length -gt 0) { return }
        foreach ($inner in [IO.Directory]::GetDirectories($folder)) { if ((Split-Path -Leaf $inner) -notin 'bin', 'obj') { $waiting.Push($inner) } }
    }
    return "$Path holds no file"
}
$resting = New-Object System.Collections.Generic.List[string]
if ($Check) {
    for ($index = 0; $index -lt $runParts.Count; $index++) {
        $name = $runParts[$index].Name
        $why = if (-not $looksAt[$name]) { 'no row of $looksAt in tools\pages.ps1 says what it looks at' }
            else { @($looksAt[$name] | ForEach-Object { Get-Missing $_ }) -join ', ' }
        if ($why) { $nothing[$index] = $why; $ended[$index] = @(); $endedNames[$name] = $true }
    }
}
try {
    while ($next -lt $runParts.Count) {
        # Start every part whose waits are over, the longest first.
        foreach ($index in $startOrder) {
            if ($running.ContainsKey($index) -or $ended.ContainsKey($index)) { continue }
            $part = $runParts[$index]
            if (@($part.After | Where-Object { -not $endedNames.ContainsKey($_) }).Count -gt 0) { continue }
            $shell = [PowerShell]::Create()
            $shell.RunspacePool = $pool
            [void]$shell.AddScript($partScript).AddArgument((Join-Path $here "$($part.Name).ps1")).AddArgument($part.With)
            $running[$index] = [pscustomobject]@{ Shell = $shell; Handle = $shell.BeginInvoke() }
        }

        # Print every part that has ended and follows the last printed, in order.
        while ($next -lt $runParts.Count -and $ended.ContainsKey($next)) {
            $part = $runParts[$next]
            if ($nothing.ContainsKey($next)) {
                $line = "tools\$($part.Name).ps1 looked at nothing: $($nothing[$next])"
                if ($looksAt[$part.Name] -and $rests[$part.Name]) { Write-Host "$line. It rests until $($rests[$part.Name])."; $resting.Add($part.Name) }
                else { Write-Host "$line."; $other.Add($line) }
                $next++
                continue
            }
            Write-PartOutput $ended[$next]
            $ended[$next] = $null
            if ($null -ne $partStopped -and $Check) {
                $line = "tools\$($part.Name).ps1 stopped with an error: $(("$partStopped" -split '\r?\n')[0])"
                Write-Host $line
                $other.Add($line)
                $next++
                continue
            }
            if ($null -ne $partStopped) { $stopped = $partStopped; break }
            if ($partExit -ne 0) {
                if (-not $Check) {
                    if ($part.Kind -eq 'page') { Write-Host "tools\$($part.Name).ps1 failed."; $failed = $true }
                    elseif ($part.Kind -eq 'printed') { Write-Host "tools\$($part.Name).ps1 -Check failed."; $failed = $true }
                    else { $failed = $true }
                } elseif ($part.Kind -eq 'page') {
                    $stalePages.Add("tools\$($part.Name).ps1")
                } elseif ($part.Kind -eq 'printed') {
                    $other.Add("tools\$($part.Name).ps1 -Check failed: correct the source its lines name")
                } else {
                    $other.Add("tools\$($part.Name).ps1 -Check failed: $($fixes[$part.Name])")
                }
            }
            $next++
        }
        if ($null -ne $stopped -or $next -ge $runParts.Count) { break }

        # Wait for the next part to end.
        $indexes = @($running.Keys)
        $handles = [System.Threading.WaitHandle[]]@($indexes | ForEach-Object { $running[$_].Handle.AsyncWaitHandle })
        [void][System.Threading.WaitHandle]::WaitAny($handles, 250)
        foreach ($index in $indexes) {
            $run = $running[$index]
            if (-not $run.Handle.IsCompleted) { continue }
            try {
                $records = @($run.Shell.EndInvoke($run.Handle))
            } catch {
                $records = @([pscustomobject]@{ PagesPartStopped = $_ })
            }
            $run.Shell.Dispose()
            $running.Remove($index)
            $ended[$index] = $records
            $endedNames[$runParts[$index].Name] = $true
        }
    }
} finally {
    foreach ($run in @($running.Values)) { try { $run.Shell.Stop(); $run.Shell.Dispose() } catch { } }
    $pool.Close()
    $pool.Dispose()
    if ($removeRunner -and $runnerFolder) { Remove-Item -LiteralPath $runnerFolder -Recurse -Force -ErrorAction SilentlyContinue }
}

# A script that stopped with an error stops this run with it, as when it ran in this run's own scope.
if ($null -ne $stopped) { throw $stopped }

if (-not $Check) {
    if ($failed) { exit 1 }
    Write-Host 'Every page is written.'
    exit 0
}

if ($resting.Count -gt 0) { Write-Host "At rest, so not checked: $($resting -join ', ')." }
if ($stalePages.Count -eq 0 -and $other.Count -eq 0) {
    Write-Host 'Every quick check passed: the pages, the sources of the printed pages, the menu paths, the record of the outside programs, the scripts, the packages, the record of the planted faults.'
    exit 0
}

if ($stalePages.Count -gt 0) {
    Write-Host "Stale: $($stalePages -join ', '). Run tools\pages.ps1 (without -Check), which writes every page, and commit what it writes."
}
foreach ($line in $other) { Write-Host $line }
exit 1
