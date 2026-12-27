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

  .\tools\contributor.ps1 -Worktree <path> -Model <sonnet|opus> -Agent <id> -Prompt <file> -Out <file>
                          [-Role builder|writer] [-ConfigFolder <folder>] [-Plan <folder>] [-Print]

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

-Print writes the configuration and the settings and prints the command line, one labelled line each (config,
settings, folder, plan, input, output, environment, command), and builds and starts nothing: the tests use it
(DM-7.2), and no test starts Claude Code.

Exit code 0 when the configuration was written (and Claude Code started), 1 when a path is not what it must be or
the build or the start failed, 2 on a usage error. It takes no switch named -Check. The script stays ASCII.

.EXAMPLE
  .\tools\contributor.ps1 -Worktree .claude\worktrees\agent-x -Model sonnet -Agent agent-x -Prompt $env:TEMP\axkit-work\prompts\agent-x.md -Out $env:TEMP\axkit-work\contributors\agent-x.txt -Print

.ROLE
  Group: coordinator
  For: coordinator
  Why: it starts an agent; a builder starts none.
  Example: .\tools\contributor.ps1 -Worktree .claude\worktrees\agent-x -Model sonnet -Agent agent-x -Prompt $env:TEMP\axkit-work\prompts\agent-x.md -Out $env:TEMP\axkit-work\contributors\agent-x.txt -Print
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

if (-not $Worktree.Trim() -or -not $Model.Trim() -or -not $Agent.Trim() -or -not $Prompt.Trim() -or -not $Out.Trim()) {
    Write-Host 'Give the worktree, the model, the id, the prompt and the output: .\tools\contributor.ps1 -Worktree <path> -Model <sonnet|opus> -Agent <id> -Prompt <file> -Out <file> [-Print].'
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
$promptPath = Get-WholePath $Prompt
if (-not (Test-Path -LiteralPath $promptPath -PathType Leaf)) {
    Write-Host "contributor: there is no prompt file $promptPath."
    exit 1
}
$outPath = Get-WholePath $Out
$cfgFolder = if ($ConfigFolder.Trim()) { Get-WholePath $ConfigFolder } else { Join-Path ([IO.Path]::GetTempPath()) 'axkit-work\contributors' }
[void][IO.Directory]::CreateDirectory($cfgFolder)
[void][IO.Directory]::CreateDirectory((Split-Path -Parent $outPath))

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
$mainCheckout = Get-MainCheckout
$besideMain = Split-Path -Parent $mainCheckout
$planPath = if ($Plan.Trim()) { (Get-WholePath $Plan).TrimEnd('\') } else { Join-Path $besideMain 'axkit-management' }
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
