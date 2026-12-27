<#
.SYNOPSIS
Starts a contributor: a local Claude Code given one unit in a worktree the coordinator made, with the development
MCP's server alone (docs/axKit/dev-mcp.md DM-7).

.DESCRIPTION
The ecosystem sprint's step 5b (the maintainer's decisions of 2026-12-26): a contributor works through the
development server's tools and Claude Code's own Read, Edit, Write, Grep and Glob, and no shell; its configuration
lists the development server alone, so that the coordinator server's tools (bring, commit, push, the lists) are not
there to call, and no role check is needed.

  .\tools\contributor.ps1 -Worktree <path> -Model <sonnet|opus> -Agent <id> -Prompt <file> -Out <file>
                          [-Role builder|writer] [-ConfigFolder <folder>] [-Print]

-Worktree is an existing worktree (its .git a file, git's mark of a linked worktree); the main checkout is refused.
-Agent is the contributor's id, letters, digits, dots, hyphens and underscores; -Role (builder unless said) and the
id reach the server as the variables AXDEV_AGENT and AXDEV_ROLE, which next_assignment gives tools\assign.ps1. The
configuration is written to -ConfigFolder (the work folder %TEMP%\axkit-work\contributors unless said) as
<id>.mcp.json: the server axdev alone, AxDevMcp.exe dev built from this repository into
%TEMP%\axkit-scratch\axdevmcp-<id>, a folder of the contributor's own (never the running app's bin, never another
contributor's running server), started by Claude Code in the worktree, its working
folder. Then, in the worktree, Claude Code starts as

  claude -p --model <model> --permission-mode auto --mcp-config <file> --strict-mcp-config
         --allowedTools Read Edit Write Grep Glob mcp__axdev__* --disallowedTools Bash PowerShell

with the prompt file on its standard input, its output to -Out and its errors to -Out with .err.txt after it, on
this console and in no window of its own; the script prints the process's id and ends, the contributor running on.

-Print writes the configuration and prints the command line, one labelled line each (config, folder, input, output,
command), and builds and starts nothing: the tests use it (DM-7.2), and no test starts Claude Code.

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
    [switch]$Print
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

# A path as given, made whole against the current location (never the process's folder, which .NET would use).
function Get-WholePath([string]$Path) {
    if ([IO.Path]::IsPathRooted($Path)) { return [IO.Path]::GetFullPath($Path) }
    return [IO.Path]::GetFullPath((Join-Path (Get-Location).Path $Path))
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
            env = [ordered]@{ AXDEV_AGENT = $Agent; AXDEV_ROLE = $Role }
        }
    }
}
$configPath = Join-Path $cfgFolder ($Agent + '.mcp.json')
[IO.File]::WriteAllText($configPath, (ConvertTo-Json -InputObject $configuration -Depth 6), (New-Object Text.UTF8Encoding($false)))

$words = @('-p', '--model', $Model, '--permission-mode', 'auto', '--mcp-config', $configPath, '--strict-mcp-config',
    '--allowedTools', 'Read', 'Edit', 'Write', 'Grep', 'Glob', 'mcp__axdev__*', '--disallowedTools', 'Bash', 'PowerShell')
# Start-Process joins its argument list with spaces and quotes nothing: a word with a space is quoted here.
$quoted = @($words | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } })

Write-Host "config: $configPath"
Write-Host "folder: $wtPath"
Write-Host "input: $promptPath"
Write-Host "output: $outPath"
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
# Outside call, program, Claude Code: a contributor's session in the worktree, the development server alone.
$process = Start-Process -FilePath $claude.Source -ArgumentList $quoted -WorkingDirectory $wtPath -RedirectStandardInput $promptPath -RedirectStandardOutput $outPath -RedirectStandardError ($outPath + '.err.txt') -NoNewWindow -PassThru
Write-Host "started: process $($process.Id), Claude Code in $wtPath, its output to $outPath."
exit 0
