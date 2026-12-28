<#
.SYNOPSIS
Starts a contributor: a local Claude Code given one unit in a worktree the coordinator made, with the development
MCP's server alone (docs/axKit/dev-mcp.md DM-7).

.DESCRIPTION
The ecosystem sprint's step 5b (the maintainer's decisions of 2026-12-26): a contributor works through the
development server's tools and Claude Code's own Read, Edit, Write, Grep and Glob, and no shell; its configuration
lists the development server alone, so that the coordinator server's tools (bring, commit, push, the lists) are not
there to call, and no role check is needed.

Its bounds (the maintainer's decision of 2026-12-27: "tightly constrained and scoped only to do what we want it to be
able to do"): Claude Code's own permissions let it write and edit inside its worktree alone, and read, search and list
its worktree and the plan alone, the folders priorities and builds of the management repository, read-only; the
coordinator's notes (.process), the other worktrees, the main checkout and the work folder stay closed. They are a
settings file beside the MCP configuration, <id>.settings.json, given with --settings: allow Read and Edit of the
worktree, Read of the plan's two folders and the development server's tools; deny Edit of the worktree's .git and
.claude, Edit of the management repository, Read of its .process and Read of the keys' folder beside it; and the
guard's one PreToolUse hook (the entry of tools\hooks\claude-guard-settings.json, its script named by its full path
in the main checkout, never the worktree's copy a contributor could change). --restricted loads no user, project or
local settings (the project's allow rules and its session hooks, which fetch and read the management repository, stay
out; --settings still holds), removes the tools that run commands or code, and confines the file tools to the working
folder and the --add-dir folders, the plan's two; the permission mode dontAsk refuses whatever no rule allows rather
than asking, since nobody answers; --tools names the built-in tools it has, Read, Edit, Write, Grep, Glob and
ToolSearch ($builtInTools below), so that no other, now or added later, is there. A path in a rule is written as Claude Code reads one on Windows: //d/work/tree for
D:\work\tree. What the contributor writes and runs through the server (its tests, DM-10.4) is code these bounds do
not hold.

  .\tools\contributor.ps1 -Worktree <path> -Model <sonnet|opus> -Agent <id> -Out <file> [-Prompt <file>]
                          [-Role builder|writer] [-ConfigFolder <folder>] [-Plan <folder>] [-Print]

The contributor's prompt is written here, to <id>.prompt.md beside the configuration: its standing words held once in
this script ($standing), the lists every unit adds its own entries to read from tools\hand-back-record.ps1 (its
Get-EntryListPaths, the one place that names them) and the development server's builder tools checked against
docs/axKit/dev-mcp.json (a tool the words name that the table does not hold refuses the start). -Prompt, when given, is
a file whose text goes after the standing words (a line such as "carry on the work already in this worktree"). The plan's
folders priorities and builds must be there: when one is missing, nothing is written and the exit code is 2.

-Worktree is an existing worktree (its .git a file, git's mark of a linked worktree); the main checkout is refused.
-Agent is the contributor's id, letters, digits, dots, hyphens and underscores; -Role (builder unless said) and the
id reach the server as the variables AXDEV_AGENT and AXDEV_ROLE, which next_assignment gives tools\assign.ps1. The
configuration is written to -ConfigFolder (the work folder %TEMP%\axkit-work\contributors unless said) as
<id>.mcp.json: the server axdev alone, AxDevMcp.exe dev built from this repository into
%TEMP%\axkit-scratch\axdevmcp-<id>, a folder of the contributor's own (never the running app's bin, never another
contributor's running server), started by Claude Code in the worktree, its working
folder. -Plan is the management repository whose priorities and builds the contributor reads (the folder
axkit-management beside the main checkout unless said; the proof run and the tests give a stand-in). Then, in the
worktree, Claude Code starts as

  claude -p --model <model> --permission-mode dontAsk --restricted --settings <settings file>
         --add-dir <plan>\priorities <plan>\builds --tools Read,Edit,Write,Grep,Glob,ToolSearch
         --mcp-config <file> --strict-mcp-config --allowedTools mcp__axdev__*

with the prompt file on its standard input, its output to -Out and its errors to -Out with .err.txt after it, on
this console and in no window of its own, and in its environment MCP_TOOL_TIMEOUT 10800000 (three hours: Claude Code's
time limit for one tool call covers the longest hand-back), AXKIT_CONTRIBUTOR the id and AXDEV_ROLE the role, so that
the guard can tell a contributor and judge it as a subagent of that type once the guard's proposal contributor-bounds
is installed (a flag that only adds limits), and so that the server's scripts (hand-back.ps1) see the mark, which is
also in the server's own environment in the configuration; the script
prints the process's id and ends, the contributor running on.

-Print writes the prompt, the configuration and the settings and prints the command line, one labelled line each (config,
settings, folder, plan, input, output, environment, command), and builds and starts nothing: the tests use it
(DM-7.2), and no test starts Claude Code.

Exit code 0 when the configuration was written (and Claude Code started), 1 when a path is not what it must be or
the build or the start failed or the words name a tool the table does not hold, 2 on a usage error or a missing folder
of the plan. It takes no switch named -Check. The script stays ASCII.

.EXAMPLE
  .\tools\contributor.ps1 -Worktree .claude\worktrees\agent-x -Model sonnet -Agent agent-x -Out $env:TEMP\axkit-work\contributors\agent-x.txt -Print
  .\tools\contributor.ps1 -Worktree .claude\worktrees\agent-x -Model sonnet -Agent agent-x -Prompt $env:TEMP\axkit-work\prompts\carry-on.md -Out $env:TEMP\axkit-work\contributors\agent-x.txt
      (carry-on.md one line after the standing words, never a whole prompt: the words would come twice)

.ROLE
  Group: coordinator
  For: coordinator
  Why: it starts an agent; a builder starts none.
  Example: .\tools\contributor.ps1 -Worktree .claude\worktrees\agent-x -Model sonnet -Agent agent-x -Out $env:TEMP\axkit-work\contributors\agent-x.txt -Print
#>
[CmdletBinding()]
param(
    [string]$Worktree = '',
    [string]$Model = '',
    [string]$Agent = '',
    [string]$Prompt = '',
    [string]$Out = '',
    [string]$Role = 'builder',
    [string]$ConfigFolder = '',
    [string]$Plan = '',
    [switch]$Print
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'ordinal.ps1')
. (Join-Path $PSScriptRoot 'hand-back-record.ps1')

# What every contributor is told, once here (the words are held in no prompt file typed by hand: working-process.md
# section 13). {server}, {lists} and each {tool_name} are filled from the tables below; a tool the table does not hold
# refuses the start.
$standing = @'
You are a contributor to axKit, a bundle of accessible Windows apps for a blind developer who uses the NVDA screen reader (.NET 10, WinForms, no third-party packages). You work alone in the git worktree you were started in, on one unit of work; a coordinator reads your report and your changes and brings them to main. Nobody is there to answer a question or a permission prompt while you work.

Your tools are Claude Code's Read, Edit, Write, Grep and Glob, and the tools of the development server (mcp__{server}__*). You have no shell. Every step a script does has a tool of that server: use the tool. Do not build a helper, a script or a workaround of your own.

The order of your work:
1. {next_assignment}: it gives you your unit. Call it first; call it again any time to see your unit.
2. {read_brief}: your brief and your unit file. Read the brief whole. It says which files you may change, what is done when, and what is not in this round. Change no file it does not name, save these lists every unit adds its own entries to, which are always yours: {lists}, and the generated pages ({write_pages} writes them).
3. Read the root CLAUDE.md of your worktree and the notes (CLAUDE.md) of each folder you change; docs/axKit/working-process.md section 3 holds for you as for a builder.
4. Do the work with Read, Edit, Write, Grep and Glob. {show} reads a decision of a specification by its id; {read_item} reads your unit's item.
5. {changes} lists every file you changed and gives one file's diff; {touches} on each file you changed: it names the test classes that read it. {run_tests} on each class or project it names.
6. {write_report}: your report, in the form the brief asks, with the headed parts "Decisions the brief did not make", "Not verified", "Looks wrong, not touched" and "Changelog" (each there, "none" when empty), and for each test you added or changed, the fault outside tests/ that makes it fail. Write that fault yourself as an entry of docs/axKit/test-proofs.json (read a few entries there for the form). A test method whose change only took checks out still needs one: a fault that fails one of the checks it still holds. {try_proofs} plants your new entries in a copy and runs their tests, so that you see each test fail on its fault before the hand-back.
7. {hand_back}. If it refuses, read why, mend, and call it again. Your work is done only when its last line says "hand-back: ok".

Never commit, push, fetch, merge or rebase. Never open a window, send a key or play a sound: the maintainer may be at this computer.

The plan: you may read the items of the priorities list and the builds list (the folders priorities and builds of ..\axkit-management beside the main checkout; {read_item} reads your own unit's item), read-only; never edit them. When your unit touches work planned or underway elsewhere, note each relation in one call of {flag_friction} with the kind related, the argument item (the words of that item's title) and one line on what bears on it, then go on.

{flag_friction}: when a step was awkward, you had to repeat it, it broke in a way that will break again, or a tool you needed was not there, call {flag_friction} once with its kind and one line, then go on. In its steps, say what you wished for in plain words, and the exact command you would have run with a shell: the PowerShell line (PowerShell is the language of axKit's developer tools), or what a tool of another language would have done, as an example. Flags are read with your report and decide what tools are built next.

How your work is judged, so that you know what counts: a hand-back that holds on the first or second call; the brief's "Done when" met and nothing outside its files changed; tests seen to fail on their faults; the steps done through the server's tools; and flags that name a real, specific friction. Not counted: the number of calls, the length of the report, or anything built that the brief did not ask for.

Your last message is your report's text, under 300 words.
'@

# A path as given, made whole against the current location (never the process's folder, which .NET would use).
function Get-WholePath([string]$Path) {
    if ([IO.Path]::IsPathRooted($Path)) { return [IO.Path]::GetFullPath($Path) }
    return [IO.Path]::GetFullPath((Join-Path (Get-Location).Path $Path))
}

# A full path as Claude Code's permission rules write one on Windows: //d/work/x for D:\work\x; $null for a path on
# no drive letter.
function ConvertTo-RulePath([string]$Path) {
    if ($Path.TrimEnd('\') -notmatch '^([A-Za-z]):\\(.+)$') { return $null }
    return '//' + $Matches[1].ToLowerInvariant() + '/' + ($Matches[2] -replace '\\', '/')
}

# The main checkout of the repository this script is in (a worktree's copy too): the folder of git's common .git.
function Get-MainCheckout {
    $ErrorActionPreference = 'Continue'
    $common = ([string](@(& git -C $root rev-parse --path-format=absolute --git-common-dir 2>$null) | Select-Object -First 1)).Trim()
    if (-not $common) { return $root }
    return (Split-Path -Parent ([IO.Path]::GetFullPath($common)))
}

if (-not $Worktree.Trim() -or -not $Model.Trim() -or -not $Agent.Trim() -or -not $Out.Trim()) {
    Write-Host 'Give the worktree, the model, the id and the output: .\tools\contributor.ps1 -Worktree <path> -Model <sonnet|opus> -Agent <id> -Out <file> [-Prompt <file>] [-Print].'
    exit 2
}
if (@('sonnet', 'opus') -cnotcontains $Model) {
    Write-Host "contributor: the model is sonnet or opus, not $Model."
    exit 2
}
if (@('builder', 'writer') -cnotcontains $Role) {
    Write-Host "contributor: the role is builder or writer, not $Role."
    exit 2
}
if ($Agent -cnotmatch '^[A-Za-z0-9][A-Za-z0-9._-]*$') {
    Write-Host "contributor: the id $Agent is letters, digits, dots, hyphens and underscores, starting with a letter or a digit."
    exit 2
}

$wtPath = (Get-WholePath $Worktree).TrimEnd('\')
if (-not (Test-Path -LiteralPath $wtPath -PathType Container)) {
    Write-Host "contributor: there is no worktree $wtPath; make it first (git worktree add)."
    exit 1
}
$gitMark = Join-Path $wtPath '.git'
if (Test-Path -LiteralPath $gitMark -PathType Container) {
    Write-Host "contributor: $wtPath is the main checkout; a contributor works in a worktree of its own."
    exit 1
}
if (-not (Test-Path -LiteralPath $gitMark -PathType Leaf)) {
    Write-Host "contributor: $wtPath is not a worktree (it has no .git file)."
    exit 1
}
$extraWords = ''
if ($Prompt.Trim()) {
    $extraPath = Get-WholePath $Prompt
    if (-not (Test-Path -LiteralPath $extraPath -PathType Leaf)) {
        Write-Host "contributor: there is no prompt file $extraPath."
        exit 1
    }
    $extraWords = [IO.File]::ReadAllText($extraPath, [Text.Encoding]::UTF8).Trim()
}

# The plan's two folders, which the contributor reads: missing, nothing is written (a start without them would only
# fail when Claude Code first reads one).
$mainCheckout = Get-MainCheckout
$besideMain = Split-Path -Parent $mainCheckout
$planPath = if ($Plan.Trim()) { (Get-WholePath $Plan).TrimEnd('\') } else { Join-Path $besideMain 'axkit-management' }
foreach ($planFolder in @('priorities', 'builds')) {
    $planFolderPath = Join-Path $planPath $planFolder
    if (-not (Test-Path -LiteralPath $planFolderPath -PathType Container)) {
        Write-Host "contributor: the plan's folder $planFolderPath is not there; nothing was written."
        exit 2
    }
}

# The prompt: the standing words, filled from the tables (the lists of tools\hand-back-record.ps1, the builder tools of
# docs/axKit/dev-mcp.json), then the text of -Prompt when given.
$tablePath = Join-Path $root 'docs\axKit\dev-mcp.json'
if (-not (Test-Path -LiteralPath $tablePath -PathType Leaf)) {
    Write-Host "contributor: the table $tablePath is not there; nothing was written."
    exit 1
}
$devServer = ([IO.File]::ReadAllText($tablePath, [Text.Encoding]::UTF8) | ConvertFrom-Json).servers.dev
$builderTools = @(@($devServer.tools) | Where-Object { $_.role -eq 'builder' } | ForEach-Object { [string]$_.name })
$notInTable = New-Object System.Collections.ArrayList
$filled = [regex]::Replace(($standing -replace "`r`n", "`n"), '\{([a-z_]+)\}', {
    param($found)
    $name = $found.Groups[1].Value
    if ($name -ceq 'server') { return [string]$devServer.name }
    if ($name -ceq 'lists') { return (@(Get-EntryListPaths) -join ', ') }
    if ($builderTools -ccontains $name) { return $name }
    if ($notInTable -cnotcontains $name) { [void]$notInTable.Add($name) }
    return $name
})
if ($notInTable.Count -gt 0) {
    Write-Host "contributor: the standing words name $($notInTable -join ', '), which docs/axKit/dev-mcp.json does not hold as a tool of the builder; nothing was written."
    exit 1
}
if ($extraWords) { $filled = $filled.TrimEnd() + "`n`n" + $extraWords }
$filled = $filled.TrimEnd() + "`n"
$outPath = Get-WholePath $Out
$cfgFolder = if ($ConfigFolder.Trim()) { Get-WholePath $ConfigFolder } else { Join-Path ([IO.Path]::GetTempPath()) 'axkit-work\contributors' }
[void][IO.Directory]::CreateDirectory($cfgFolder)
[void][IO.Directory]::CreateDirectory((Split-Path -Parent $outPath))
$promptPath = Join-Path $cfgFolder ($Agent + '.prompt.md')
[IO.File]::WriteAllText($promptPath, $filled, (New-Object Text.UTF8Encoding($false)))

# The development server alone (DM-1.2, DM-6.2): never the coordinator server, in any configuration written here.
# One build folder per contributor (DM-7.1): a server that runs locks its exe, and the next contributor's build must
# not meet it.
$serverFolder = Join-Path ([IO.Path]::GetTempPath()) ('axkit-scratch\axdevmcp-' + $Agent)
$serverExe = Join-Path $serverFolder 'AxDevMcp.exe'
$configuration = [ordered]@{
    mcpServers = [ordered]@{
        axdev = [ordered]@{
            type = 'stdio'
            command = $serverExe
            args = @('dev')
            env = [ordered]@{ AXDEV_AGENT = $Agent; AXDEV_ROLE = $Role; AXKIT_CONTRIBUTOR = $Agent }
        }
    }
}
$configPath = Join-Path $cfgFolder ($Agent + '.mcp.json')
[IO.File]::WriteAllText($configPath, (ConvertTo-Json -InputObject $configuration -Depth 6), (New-Object Text.UTF8Encoding($false)))

# The bounds (the header): what the contributor's own tools may write and read, as Claude Code's permission rules.
$worktreeRule = ConvertTo-RulePath $wtPath
$planRule = ConvertTo-RulePath $planPath
$keysRule = ConvertTo-RulePath (Join-Path $besideMain 'axkit-keys')
if (-not $worktreeRule -or -not $planRule -or -not $keysRule) {
    Write-Host "contributor: the worktree $wtPath, the plan $planPath and the main checkout $mainCheckout must each be on a drive letter, for Claude Code's rules."
    exit 1
}
# The guard's one PreToolUse entry, as the maintainer installs it, its script the main checkout's by its full path.
$guardScript = Join-Path $mainCheckout 'tools\hooks\claude-guard.ps1'
$guardEntry = Join-Path $mainCheckout 'tools\hooks\claude-guard-settings.json'
if (-not (Test-Path -LiteralPath $guardScript -PathType Leaf) -or -not (Test-Path -LiteralPath $guardEntry -PathType Leaf)) {
    Write-Host "contributor: the guard $guardScript or its entry $guardEntry is not there; nothing was written."
    exit 1
}
$guardHook = ([IO.File]::ReadAllText($guardEntry, [Text.Encoding]::UTF8) | ConvertFrom-Json).hook
foreach ($hookCommand in @($guardHook.hooks)) {
    $hookCommand.args = @(@($hookCommand.args) | ForEach-Object { if ("$_" -like '*/tools/hooks/claude-guard.ps1') { $guardScript } else { "$_" } })
}
$settings = [ordered]@{
    permissions = [ordered]@{
        allow = @("Read($worktreeRule/**)", "Edit($worktreeRule/**)", "Read($planRule/priorities/**)", "Read($planRule/builds/**)", 'mcp__axdev__*')
        deny = @("Edit($worktreeRule/.git)", "Edit($worktreeRule/.git/**)", "Edit($worktreeRule/.claude/**)", "Edit($planRule/**)", "Read($planRule/.process/**)", "Read($keysRule/**)")
    }
    hooks = [ordered]@{ PreToolUse = @($guardHook) }
}
$settingsPath = Join-Path $cfgFolder ($Agent + '.settings.json')
[IO.File]::WriteAllText($settingsPath, (ConvertTo-Json -InputObject $settings -Depth 6), (New-Object Text.UTF8Encoding($false)))

# Claude Code's time limit for one tool call, in milliseconds: three hours, past the longest hand-back.
$environment = [ordered]@{ MCP_TOOL_TIMEOUT = '10800000'; AXKIT_CONTRIBUTOR = $Agent; AXDEV_ROLE = $Role }

# The built-in tools of Claude Code the contributor has, an allow-list (--tools): its file tools, and ToolSearch, which
# loads the server's deferred tools. Every other built-in tool, today's and those Claude Code adds later (a shell, the
# web, agents, worktrees, notifications, plugins, schedules), is not there at all; a deny list could not keep up.
$builtInTools = 'Read,Edit,Write,Grep,Glob,ToolSearch'
$words = @('-p', '--model', $Model, '--permission-mode', 'dontAsk', '--restricted', '--settings', $settingsPath,
    '--add-dir', (Join-Path $planPath 'priorities'), (Join-Path $planPath 'builds'), '--tools', $builtInTools,
    '--mcp-config', $configPath, '--strict-mcp-config', '--allowedTools', 'mcp__axdev__*')
# Start-Process joins its argument list with spaces and quotes nothing: a word with a space is quoted here.
$quoted = @($words | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } })

Write-Host "config: $configPath"
Write-Host "settings: $settingsPath"
Write-Host "folder: $wtPath"
Write-Host "plan: $planPath"
Write-Host "input: $promptPath"
Write-Host "output: $outPath"
Write-Host ('environment: ' + (@($environment.Keys | ForEach-Object { $_ + '=' + $environment[$_] }) -join ' '))
Write-Host ('command: claude ' + ($quoted -join ' '))
if ($Print) { exit 0 }

# The server, built from this repository into its scratch folder; a bare build is followed by the build server's end.
& dotnet build (Join-Path $root 'tools\AxDevMcp\AxDevMcp.csproj') -c Release -o $serverFolder -v q -nologo
$built = $LASTEXITCODE
& dotnet build-server shutdown | Out-Null
if ($built -ne 0 -or -not (Test-Path -LiteralPath $serverExe -PathType Leaf)) {
    Write-Host "contributor: the build of tools\AxDevMcp into $serverFolder failed (exit $built); nothing was started."
    exit 1
}

$claude = Get-Command claude -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if ($null -eq $claude) {
    Write-Host 'contributor: Claude Code (claude) is not on the PATH; nothing was started.'
    exit 1
}
# Start-Process of Windows PowerShell takes no environment of its own: the child inherits this process's, set for the
# start and put back after it.
$before = @{}
foreach ($key in $environment.Keys) {
    $before[$key] = [Environment]::GetEnvironmentVariable($key, 'Process')
    [Environment]::SetEnvironmentVariable($key, $environment[$key], 'Process')
}
try {
    # Outside call, program, Claude Code: a contributor's session in the worktree, the development server alone.
    $process = Start-Process -FilePath $claude.Source -ArgumentList $quoted -WorkingDirectory $wtPath -RedirectStandardInput $promptPath -RedirectStandardOutput $outPath -RedirectStandardError ($outPath + '.err.txt') -NoNewWindow -PassThru
} finally {
    foreach ($key in $environment.Keys) { [Environment]::SetEnvironmentVariable($key, $before[$key], 'Process') }
}
Write-Host "started: process $($process.Id), Claude Code in $wtPath, its output to $outPath."
exit 0
