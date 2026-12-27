<#
.SYNOPSIS
Prints the standing tools of the repository, one line a script with its options, from each script's own header; or
the page a builder or the coordinator is started with (-For); or who starts each script (-Starters); or checks that
every script has the header the pages are made of (-Check).

.DESCRIPTION
The page is for the assistant at the start of a session and after its context was summarized: what can be done with
a tool that exists, before anything is written for the occasion (the review of the sessions up to 2026-12-17: 44
scripts written for one occasion in a day and a half, and a fix proposed that tools\item.ps1 had had for three
weeks, because the list of the tools was not in view). Nothing of it is written by hand, so it cannot go stale: a
line is the script's path, the first sentence of its .SYNOPSIS, and the names of its parameters, read with
PowerShell's own parser. The scripts are those of the repository's top folder and of tools\; the hooks are not
tools to call and are left out.

Every script says in its header who uses it and what for, in a .ROLE section of four lines (.ROLE is a keyword
PowerShell's help knows, so Get-Help still reads the header):
  Group: <one of the groups below>
  For: <builder, coordinator, writer or scripts; one or more, with commas>
  Why: <a few words, for a tool of the group "coordinator": why it is not a builder's>
  Example: <one command line that runs as written from the repository's top or a worktree's>
"scripts" means that other scripts or a hook start it, nobody by hand. The groups, in a builder's order of work:
find, test, window, check, write; then coordinator (the coordinator's own work: bring, commit, push, the lists, a
brief, the NVDA pass), session, pages, release, measure, make and helper. The four scripts the guard keeps for the
maintainer (commit.ps1, push-check.ps1, push-and-watch.ps1, release-key.ps1) carry their .ROLE in their own headers
like every other script, since his yes of 2026-12-22.

-For builder prints the page a builder is started with (tools\brief.ps1 names it in one line): the tools it may run,
by group in the order of its work, each with its sentence and its one example line, and last the tools that are not
its own with why. -For writer prints the same for a writer, the agent that changes documents and tables alone (its
mayRun in docs\axKit\roles.json): the builder's groups, the tools whose For line names writer, then the tools that are
not its own. -For coordinator prints the same for the coordinator, every group. The pages are printed from the
headers, never kept by hand.

-Starters prints, for every script, who names it, by kind: a hook (tools\hooks, .claude), GitHub (.github),
process.json, the map of the rules or the planted faults (rules), another script (a .ps1 or a program under tools),
a test, a document; the day it last changed; and "once" when its header says it is for one occasion. It is the list
the clean-up of the tools reads (docs/axKit/inventory.md, question 58): a script nothing starts and no document names
is a candidate to remove. A name is found as <name>.ps1 or, in a script, as '<name>' (tools\pages.ps1 names its page
scripts so); a word that only looks like a name is counted too, so the list may say too much, never too little.

-About <words> prints, for each script whose path or synopsis holds the words, its whole header: what it is for,
its forms and its examples. That is the page to read before using a tool for the first time in a session.

-Check prints no page. It fails, with a line for each, when a script has no .SYNOPSIS or no .ROLE, a group or a user
off the lists, a tool of the coordinator's group without its Why, a builder's or a writer's tool outside the
builder's groups, or
an example that does not parse or does not name the script by its own path (.\tools\<name>.ps1); when the
builder's page is 120 lines or more; and when an example of the group find, which only reads and prints, ends with
a code other than 0 when run as written from the repository's top (each such example run once, all at the same time,
by the PowerShell that runs the check; one that has not ended in five minutes is a fault too), so that the line a
builder is given runs. An example whose script starts a build of dotnet, itself or through a script it names, is not
run, since a build beside the other quick checks or a test run takes the same folders; the last line names those. tools\pages.ps1 runs it among the quick checks. Nothing is written to disk. The script stays ASCII.

.EXAMPLE
  .\tools\toolbox.ps1                 every tool, one line each
  .\tools\toolbox.ps1 -For builder    the page a builder is started with
  .\tools\toolbox.ps1 -For writer     the page a writer is started with
  .\tools\toolbox.ps1 -About commit   the whole header of each script that has to do with a commit
  .\tools\toolbox.ps1 -Starters       who starts each script, for the clean-up
  .\tools\toolbox.ps1 -Check          every script has its synopsis and its role

.ROLE
  Group: find
  For: builder, coordinator, writer
  Example: .\tools\toolbox.ps1 -For builder
#>
[CmdletBinding()]
param([switch]$Check, [string]$About = '', [string]$For = '', [switch]$Starters)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')

# The groups, in a builder's order of work, each with its heading on the builder's page and on the coordinator's.
$groupNames = @('find', 'test', 'window', 'check', 'write', 'coordinator', 'session', 'pages', 'release', 'measure', 'make', 'helper')
$builderGroups = @('find', 'test', 'window', 'check', 'write')
$headings = @{
    'find' = 'Find where a thing is, before you change it'
    'test' = 'Run the tests of what you changed'
    'window' = 'Play the window scripts you wrote or changed'
    'check' = 'Check before the report'
    'write' = 'Write what you owe, through its tool'
    'coordinator' = 'The coordinator''s own: a brief, a bring, a commit, a push, the lists, the NVDA pass'
    'session' = 'The start of a session and the repositories beside this one'
    'pages' = 'The generated pages: tools\pages.ps1 writes them all, never one by hand'
    'release' = 'A release and the Store, at the maintainer''s word'
    'measure' = 'Measures: times, tokens, starts, health'
    'make' = 'Making things: an app, icons, a package, sounds, pictures'
    'helper' = 'Helpers: what other scripts dot-source or start, and the wrappers of a command''s output'
}
$userNames = @('builder', 'coordinator', 'writer', 'scripts')
# The readers -For prints a page for: every user but scripts, which nobody starts by hand.
$readerNames = @($userNames | Where-Object { $_ -ne 'scripts' })

$files = @(Get-ChildItem -LiteralPath $root -Filter *.ps1 -File) + @(Get-ChildItem -LiteralPath $PSScriptRoot -Filter *.ps1 -File)
$files = @(Sort-Ordinal $files { $_.FullName.Substring($root.Length + 1) })

# A header's .ROLE: its four labelled lines, each read alone; Found says whether the section is there.
function Read-Role([string]$header) {
    $role = @{ Found = $false; Group = ''; For = @(); Why = ''; Example = '' }
    $section = [regex]::Match($header, '(?s)\.ROLE[ \t]*\r?\n(.*?)(?=\r?\n[ \t]*\r?\n|\r?\n[ \t]*\.[A-Z]+\b|\r?\n#>|#>)')
    if (-not $section.Success) { return $role }
    $role.Found = $true
    foreach ($line in ($section.Groups[1].Value -split '\r?\n')) {
        $field = [regex]::Match($line, '^\s*(Group|For|Why|Example):\s*(.*?)\s*$')
        if (-not $field.Success) { continue }
        $value = $field.Groups[2].Value
        switch ($field.Groups[1].Value) {
            'Group' { $role.Group = $value.ToLowerInvariant() }
            'For' { $role.For = @($value -split ',' | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ }) }
            'Why' { $role.Why = $value }
            'Example' { $role.Example = $value }
        }
    }
    return $role
}

# One script as the pages show it: its path from the repository's top, its synopsis as one line, its parameters'
# names, its whole header for -About, and its role.
function Get-Tool($file) {
    $tokens = $null
    $errors = $null
    $ast = [System.Management.Automation.Language.Parser]::ParseFile($file.FullName, [ref]$tokens, [ref]$errors)
    $options = @()
    if ($null -ne $ast.ParamBlock) { $options = @($ast.ParamBlock.Parameters | ForEach-Object { '-' + $_.Name.VariablePath.UserPath }) }
    # The header is the file's first block comment, and the synopsis is read from its text: PowerShell's own reading
    # (GetHelpContent) gives none for a script that is dot-sourced and starts with a function, since the comment
    # then counts as that function's.
    $header = ''
    $comment = $tokens | Where-Object { $_.Kind -eq 'Comment' -and $_.Text.StartsWith('<#') } | Select-Object -First 1
    if ($null -ne $comment) { $header = $comment.Text }
    $synopsis = ''
    $found = [regex]::Match($header, '(?s)\.SYNOPSIS[ \t]*\r?\n(.*?)(\r?\n[ \t]*\r?\n|\r?\n[ \t]*\.[A-Z]+\b|#>)')
    if ($found.Success) { $synopsis = (($found.Groups[1].Value -split '\s+') -join ' ').Trim() }
    $path = $file.FullName.Substring($root.Length + 1)
    $role = Read-Role $header
    return [pscustomobject]@{ Path = $path; Synopsis = $synopsis; Options = $options; Header = $header; Role = $role }
}

# The first sentence of a synopsis: up to the first full stop that ends one, or the whole synopsis.
function Get-Sentence([string]$synopsis) {
    $sentence = $synopsis
    $end = [regex]::Match($sentence, '[.;:](\s|$)')
    if ($end.Success -and $end.Index -ge 20) { $sentence = $sentence.Substring(0, $end.Index) }
    return $sentence.TrimEnd('.')
}

# What is wrong with a tool's role, a line each; none when it holds.
function Get-RoleFaults($tool) {
    $faults = @()
    $role = $tool.Role
    $where = "$($tool.Path)"
    if (-not $role.Found) { return @("${where}: no .ROLE in its header (Group, For, Example), so the pages for a builder and the coordinator have no place for it (tools\toolbox.ps1).") }
    if ($groupNames -notcontains $role.Group) { $faults += "${where}: its .ROLE names the group '$($role.Group)', not one of $($groupNames -join ', ')." }
    if ($role.For.Count -eq 0) { $faults += "${where}: its .ROLE has no For line (builder, coordinator, writer or scripts)." }
    foreach ($user in $role.For) { if ($userNames -notcontains $user) { $faults += "${where}: its .ROLE names the user '$user', not one of $($userNames -join ', ')." } }
    if ($role.Group -eq 'coordinator' -and -not $role.Why) { $faults += "${where}: a tool of the coordinator's group says Why in its .ROLE: the builder's page names it with that reason." }
    if ($role.For -contains 'builder' -and $builderGroups -notcontains $role.Group) { $faults += "${where}: a builder's tool is in one of the builder's groups ($($builderGroups -join ', ')), not '$($role.Group)'." }
    if ($role.For -contains 'writer' -and $builderGroups -notcontains $role.Group) { $faults += "${where}: a writer's tool is in one of the builder's groups ($($builderGroups -join ', ')), not '$($role.Group)'." }
    if (-not $role.Example) {
        $faults += "${where}: its .ROLE has no Example line."
    } else {
        $own = [regex]::Escape('.\' + $tool.Path)
        if ($role.Example -notmatch "(^|[\s|;(])$own(\s|;|\)|$)") { $faults += "${where}: its Example names the script as .\$($tool.Path), the way it runs from the repository's top: $($role.Example)" }
        $parseTokens = $null
        $parseErrors = $null
        [void][System.Management.Automation.Language.Parser]::ParseInput($role.Example, [ref]$parseTokens, [ref]$parseErrors)
        if ($parseErrors.Count -gt 0) { $faults += "${where}: its Example does not parse as PowerShell: $($parseErrors[0].Message)" }
    }
    return $faults
}

# Whether a script starts a build of dotnet, itself or through a script of the repository it calls with & (as
# & (Join-Path $PSScriptRoot 'coverage.ps1') or & .\tools\coverage.ps1): its code is what follows its header, its
# comment lines left out, and a line that starts dotnet, or calls it with &, is a start.
$buildsCache = @{}
function Test-Builds([string]$path) {
    $name = [IO.Path]::GetFileName($path).ToLowerInvariant()
    if ($buildsCache.ContainsKey($name)) { return $buildsCache[$name] }
    $buildsCache[$name] = $false
    $file = @((Join-Path $root $name), (Join-Path $PSScriptRoot $name)) | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
    if (-not $file) { return $false }
    $text = [IO.File]::ReadAllText($file)
    $close = $text.IndexOf('#>')
    $code = if ($close -ge 0) { $text.Substring($close + 2) } else { $text }
    $code = (@($code -split '\r?\n') | Where-Object { $_ -notmatch '^\s*#' }) -join "`n"
    $builds = [regex]::IsMatch($code, '(?m)^\s*(&\s*)?dotnet\s|&\s*dotnet\b')
    if (-not $builds) {
        foreach ($named in [regex]::Matches($code, '&\s*\(?\s*(Join-Path\b[^\r\n]*?|[^\s''"]*[\\/])[''"]?(?<n>[\w-]+\.ps1)\b')) {
            $other = $named.Groups['n'].Value
            if ($other.ToLowerInvariant() -ne $name -and (Test-Builds $other)) { $builds = $true; break }
        }
    }
    $buildsCache[$name] = $builds
    return $builds
}

# The page of one reader, by group in the order of the work.
function Get-Page([string]$who) {
    $lines = New-Object System.Collections.Generic.List[string]
    if ($who -eq 'builder') {
        $lines.Add('# The builder''s tools, in the order of the work. The line under each runs as written from your worktree''s root.')
        $lines.Add('# Every tool with its options: .\tools\toolbox.ps1. One tool''s whole header, its forms and examples: .\tools\toolbox.ps1 -About <words>.')
        $order = $builderGroups
    } elseif ($who -eq 'writer') {
        $lines.Add('# The writer''s tools, in the order of the work: a writer changes documents and tables alone. The line under each runs as written from your worktree''s root.')
        $lines.Add('# Every tool with its options: .\tools\toolbox.ps1. One tool''s whole header, its forms and examples: .\tools\toolbox.ps1 -About <words>.')
        $order = $builderGroups
    } else {
        $lines.Add('# The coordinator''s tools, by group. The line under each runs as written from the checkout''s top.')
        $lines.Add('# The builder''s page: .\tools\toolbox.ps1 -For builder. One tool''s whole header: .\tools\toolbox.ps1 -About <words>.')
        $order = $groupNames
    }
    foreach ($group in $order) {
        $inGroup = @($tools | Where-Object { $_.Role.Group -eq $group -and $_.Role.For -contains $who })
        if ($inGroup.Count -eq 0) { continue }
        $lines.Add('')
        $lines.Add("## $($headings[$group])")
        foreach ($tool in $inGroup) {
            $lines.Add("- $($tool.Path): $(Get-Sentence $tool.Synopsis).")
            $lines.Add("    $($tool.Role.Example)")
        }
    }
    if ($who -eq 'builder' -or $who -eq 'writer') {
        $lines.Add('')
        $lines.Add('## Not yours: the coordinator''s. What you need of one goes into your report.')
        foreach ($tool in @($tools | Where-Object { $_.Role.Group -eq 'coordinator' })) {
            $lines.Add("- $($tool.Path): $($tool.Role.Why).")
        }
    }
    return , $lines.ToArray()
}

$tools = @($files | ForEach-Object { Get-Tool $_ })

if ($Check) {
    $faults = @()
    foreach ($tool in $tools) {
        if (-not $tool.Synopsis) { $faults += "$($tool.Path): no .SYNOPSIS in its header, so the page of the tools has no line for it (tools\toolbox.ps1)." }
        $faults += @(Get-RoleFaults $tool)
    }
    if ($faults.Count -eq 0) {
        $builderLines = (Get-Page 'builder').Count
        if ($builderLines -ge 120) { $faults += "The builder's page is $builderLines lines, and it stays under 120: give fewer tools For: builder, or shorter examples." }
    }
    # The examples of the group find only read and print: each is run once, as written from the repository's top, all
    # at the same time, so that the line a builder is given runs (an example that named a class where the script takes
    # an id once ended with 1). One whose role does not hold is not run: its fault is said above. Nor is one whose
    # script builds, itself or through a script it starts (coverage.ps1 builds the runner, and inventory.ps1 starts
    # coverage.ps1): a build beside the quick checks' others, or beside a test run, takes the same folders.
    $find = @($tools | Where-Object { $_.Role.Group -eq 'find' -and @(Get-RoleFaults $_).Count -eq 0 })
    $runnable = @($find | Where-Object { -not (Test-Builds $_.Path) })
    $building = @($find | Where-Object { Test-Builds $_.Path } | ForEach-Object { $_.Path })
    $shell = [Diagnostics.Process]::GetCurrentProcess().MainModule.FileName
    $running = @()
    foreach ($tool in $runnable) {
        $start = New-Object Diagnostics.ProcessStartInfo
        $start.FileName = $shell
        $start.Arguments = '-NoProfile -ExecutionPolicy Bypass -Command "' + ($tool.Role.Example -replace '"', '\"') + '; exit $LASTEXITCODE"'
        $start.WorkingDirectory = $root
        $start.UseShellExecute = $false
        $start.CreateNoWindow = $true
        $start.RedirectStandardOutput = $true
        $start.RedirectStandardError = $true
        $process = [Diagnostics.Process]::Start($start)
        # Both streams are read as the process writes them, so that neither fills and holds it.
        $running += [pscustomobject]@{ Tool = $tool; Process = $process; Out = $process.StandardOutput.ReadToEndAsync(); Err = $process.StandardError.ReadToEndAsync() }
    }
    foreach ($one in $running) {
        $where = $one.Tool.Path
        if (-not $one.Process.WaitForExit(300000)) {
            try { $one.Process.Kill() } catch { }
            $faults += "${where}: its Example had not ended after five minutes when run as written: $($one.Tool.Role.Example)"
            continue
        }
        $one.Process.WaitForExit()
        if ($one.Process.ExitCode -ne 0) {
            $printed = @(("$($one.Out.Result)`n$($one.Err.Result)" -split '\r?\n') | Where-Object { $_.Trim() })
            $last = if ($printed.Count -gt 0) { $printed[$printed.Count - 1].Trim() } else { 'nothing printed' }
            $faults += "${where}: its Example ends with $($one.Process.ExitCode) when run as written: $last"
        }
    }
    foreach ($fault in $faults) { Write-Host $fault }
    if ($faults.Count -gt 0) { exit 1 }
    $notRun = if ($building.Count -gt 0) { "; not run, since the script builds: $($building -join ', ')" } else { '' }
    Write-Host "The pages of the tools can be printed: $($tools.Count) scripts, each with its synopsis and its role; $($runnable.Count) examples of the group find run as written$notRun."
    exit 0
}

if ($For) {
    $who = $For.ToLowerInvariant()
    if ($readerNames -notcontains $who) {
        Write-Output "-For takes $($readerNames -join ', '). A second reader runs no tool: it reads with Read, Grep and git diff, status and log alone (tools\brief.ps1 -Reader)."
        exit 2
    }
    $faulty = @($tools | Where-Object { @(Get-RoleFaults $_).Count -gt 0 })
    foreach ($tool in $faulty) { foreach ($fault in @(Get-RoleFaults $tool)) { Write-Output "# Left out: $fault" } }
    Get-Page $who | ForEach-Object { Write-Output $_ }
    exit 0
}

if ($Starters) {
    # The files that can start or name a script: what git tracks under these places, read once each.
    $ErrorActionPreference = 'Continue'
    $tracked = @(& git -C $root ls-files 2>$null)
    $ErrorActionPreference = 'Stop'
    $kindOf = {
        param([string]$path)
        if ($path -like 'tools/hooks/*' -or $path -like '.claude/*') { return 'hook' }
        if ($path -like '.github/*') { return 'github' }
        if ($path -eq 'docs/axKit/process.json') { return 'process' }
        if ($path -eq 'docs/axKit/rules.json' -or $path -eq 'docs/axKit/planted-faults.json') { return 'rules' }
        if ($path -like '*.ps1' -or ($path -like 'tools/*' -and $path -like '*.cs')) { return 'script' }
        if ($path -like 'tests/*' -and $path -like '*.cs') { return 'test' }
        if ($path -like '*.md' -and $path -ne 'CHANGELOG.md') { return 'document' }
        return ''
    }
    $sources = @()
    foreach ($path in $tracked) {
        $kind = & $kindOf $path
        if (-not $kind) { continue }
        $full = Join-Path $root ($path -replace '/', '\')
        if (-not (Test-Path -LiteralPath $full -PathType Leaf)) { continue }
        $sources += [pscustomobject]@{ Path = $path; Kind = $kind; Text = [IO.File]::ReadAllText($full) }
    }
    Write-Output "# Who starts each script: by kind, the files that name it (hook, github, process, rules, script, test, document); the day it last changed; once, when its header says it is for one occasion."
    foreach ($tool in $tools) {
        $own = $tool.Path -replace '\\', '/'
        $base = [IO.Path]::GetFileNameWithoutExtension($tool.Path)
        $named = '(?<![\w.-])' + [regex]::Escape("$base.ps1")
        $quoted = "'" + [regex]::Escape($base) + "'"
        $byKind = [ordered]@{}
        foreach ($source in $sources) {
            if ($source.Path -eq $own) { continue }
            $hit = [regex]::IsMatch($source.Text, $named, 'IgnoreCase')
            if (-not $hit -and $source.Kind -eq 'script' -and $source.Path -like '*.ps1') { $hit = [regex]::IsMatch($source.Text, $quoted) }
            if (-not $hit) { continue }
            if (-not $byKind.Contains($source.Kind)) { $byKind[$source.Kind] = New-Object System.Collections.Generic.List[string] }
            $byKind[$source.Kind].Add([IO.Path]::GetFileName($source.Path))
        }
        $ErrorActionPreference = 'Continue'
        $day = "$(& git -C $root log -1 --format=%cs -- $own 2>$null)".Trim()
        $ErrorActionPreference = 'Stop'
        if (-not $day) { $day = 'not committed' }
        $parts = @()
        foreach ($kind in $byKind.Keys) {
            $names = @($byKind[$kind])
            if ($kind -eq 'script' -or $kind -eq 'hook' -or $kind -eq 'github' -or $kind -eq 'test') { $parts += "${kind}: $((@(Sort-Ordinal $names)) -join ', ')" }
            else { $parts += "${kind}: $($names.Count)" }
        }
        if ($parts.Count -eq 0) { $parts = @('nobody') }
        $once = ''
        if ($tool.Header -match '(?i)\b(for one occasion|one occasion only|for one use|run only once)\b') { $once = '; once' }
        Write-Output "$($tool.Path) ($day$once): $($parts -join '; ')"
    }
    exit 0
}

if ($About) {
    $found = @($tools | Where-Object { $_.Path.IndexOf($About, [StringComparison]::OrdinalIgnoreCase) -ge 0 -or $_.Synopsis.IndexOf($About, [StringComparison]::OrdinalIgnoreCase) -ge 0 })
    if ($found.Count -eq 0) { Write-Output "No script's path or synopsis holds '$About'. Every tool: .\tools\toolbox.ps1"; exit 1 }
    foreach ($tool in $found) {
        Write-Output "# $($tool.Path)"
        Write-Output $tool.Header
        Write-Output ''
    }
    exit 0
}

Write-Output "# The standing tools: $($tools.Count) scripts. The whole header of one: .\tools\toolbox.ps1 -About <words>; a builder's page: .\tools\toolbox.ps1 -For builder"
foreach ($tool in $tools) {
    $with = ''
    if ($tool.Options.Count -gt 0) { $with = ' [' + ($tool.Options -join ' ') + ']' }
    Write-Output "$($tool.Path)$with`: $(Get-Sentence $tool.Synopsis)."
}
exit 0
