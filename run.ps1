<#
.SYNOPSIS
  Builds axKit and starts one of its apps (the EXAMPLE lines below): axChatCloud on a project folder by default.

.EXAMPLE
  .\run.ps1                                  # axChatCloud on the current folder
  .\run.ps1 C:\src\myproject                 # axChatCloud on that folder
  .\run.ps1 C:\src\myproject -- --resume     # extra arguments go to claude (default: --continue)
  .\run.ps1 C:\src\myproject -New            # a new conversation (PowerShell swallows a bare --)
  .\run.ps1 -App down C:\notes\todo.md       # axDown on that file
  .\run.ps1 -App down                        # axDown on docs\axDown\tutorial.md, the guided tour with every Markdown structure to practise on
  .\run.ps1 -App json C:\x\settings.json     # axJSON on that file
  .\run.ps1 -App terminal C:\src\myproject   # axTerminal with a shell in that folder
  .\run.ps1 -App media C:\Music\Dune         # axMedia on the folder's sound and video files
  .\run.ps1 -App read C:\notes\README.md     # axRead on the file, read-only
  .\run.ps1 -App open                        # axOpen, the launcher: its field shown; it keeps running
  .\run.ps1 -App process                     # axProcess
  .\run.ps1 -App list C:\my\tasks            # axList on a folder of lists
  .\run.ps1 -App pass C:\Vault\mine.kdbx     # axPass on a KeePass database
  .\run.ps1 -App calc                        # axCalc, the calculator
  .\run.ps1 -App clipboard                   # axClipboard, the clipboard history
  .\run.ps1 -NoBuild                         # skip the build, just start
  .\run.ps1 -Test                            # run the unit tests instead (test.ps1: every test project, in Release, without the slow set)

  If PowerShell refuses to run scripts: powershell -ExecutionPolicy Bypass -File .\run.ps1
  Close a running axKit window first: the build writes into the folder it holds open. What runs in the background from
  the same folder is ended before the build: axOpen, axClipboard, axHelp with its hidden conversation, axTemplate's
  launcher, and a broker of axKit Tools whose Claude Code has ended; the background apps and the launcher are started
  hidden after it, whether they ran before or not.

.ROLE
  Group: coordinator
  For: coordinator
  Why: it shows a window on the maintainer's desktop; a builder plays window scripts on the hidden desktop
  Example: .\run.ps1 -App calc
#>
[CmdletBinding()]
param(
    # The app to start: the verb AxKit.exe takes (docs/axKit/SPEC.md AX-1), one of Dispatch.Apps' (src/AxKit.Core/Dispatch.cs,
    # read by tools/apps.ps1, so that a new app needs no line here). axChatCloud unless said otherwise.
    [string]$App = 'chatcloud',

    # axChatCloud's project folder (default: the current folder), axDown's file (default: docs\axDown\tutorial.md),
    # axJSON's file (default: an empty document),
    # axTerminal's folder, axFile's folder
    # or file (default: the last folder opened), axMedia's file or folder (default: an empty queue), or axRead's
    # file (default: an empty window), axList's folder or axPass's database (default: the last one). axOpen, axProcess, axCalc and axClipboard take none.
    [Parameter(Position = 0)]
    [Alias('Project')]
    [string]$Path,

    [switch]$NoBuild,
    [switch]$Test,
    [switch]$New,

    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$ClaudeArgs
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

# A PowerShell started for this script alone (Explorer's Run with PowerShell, the Run dialog) closes its window when the
# script ends, and the reason of a failure with it: there, a failure waits for Enter. In a shell that stays, and with
# no keyboard to answer (input redirected), nothing waits.
function Stop-Run([int]$Code) {
    if ([Environment]::CommandLine -match 'run\.ps1' -and -not [Console]::IsInputRedirected) {
        Read-Host 'axKit did not start; the reason is above. Press Enter to close' | Out-Null
    }
    exit $Code
}
trap {
    Write-Host ($_ | Out-String)
    Stop-Run 1
}

# The apps, off Dispatch.Apps without a build. A verb is matched without case, as AxKit.exe matches it.
. (Join-Path $root 'tools\apps.ps1')
$apps = @(Get-AxKitApps $root)
$chosen = $apps | Where-Object { $_.Verb -eq $App } | Select-Object -First 1
if (-not $chosen) {
    Write-Host "There is no app '$App'. -App takes one of: $(($apps | ForEach-Object Verb) -join ', ')."
    Stop-Run 1
}
$App = $chosen.Verb

if ($Test) {
    # test.ps1: every test project, without the slow set, in one run over a solution filter of the test projects, in
    # Release (the whole solution would build src\AxKit into the bin\Debug a running axKit holds open).
    & (Join-Path $root 'test.ps1')
    exit $LASTEXITCODE
}

# The .NET version is Directory.Build.props' AxKitDotNet, the one place it is set.
$dotnet = ([xml](Get-Content (Join-Path $root 'Directory.Build.props') -Raw)).Project.PropertyGroup.AxKitDotNet
$exe = Join-Path $root "src\AxKit\bin\Debug\$dotnet-windows\AxKit.exe"

if (-not $NoBuild) {
    # The background apps started from this build, axOpen, axClipboard and axHelp, keep running after every
    # window has closed, and hold the folder the build writes into: each is ended before the build and started again,
    # hidden, from the new one after, so that the hotkey runs the new code (asked 2026-10-23). axOpen keeps no unsaved
    # state; axClipboard's history is in memory unless it is kept, and starts empty again; axHelp keeps
    # its settings in its file. Any app started as "AxKit.exe <verb> --hidden" is one of them, whatever its verb: one
    # started before a rename still runs under the verb it had then. axTemplate's launcher has its own lines below.
    $backgroundLine = 'AxKit\.exe"?\s+(?:(open|clipboard|help)(?:\s|$)|(?!template\s)(\w+)\s+--hidden(?:\s|$))'
    $background = @(Get-CimInstance Win32_Process -Filter "Name = 'AxKit.exe'" |
        Where-Object { $_.ExecutablePath -eq $exe -and $_.CommandLine -match $backgroundLine } |
        ForEach-Object {
            $line = [regex]::Match($_.CommandLine, $backgroundLine)
            [pscustomobject]@{ Id = $_.ProcessId; Verb = $line.Groups[1].Value + $line.Groups[2].Value }
        })
    foreach ($process in $background) {
        Write-Host "Ending axKit $($process.Verb) (process $($process.Id)), which holds the build folder; the background apps start again after the build."
        Stop-Process -Id $process.Id -Force
        Wait-Process -Id $process.Id -Timeout 10 -ErrorAction SilentlyContinue
    }

    # axTemplate's launcher (AxKit.exe template --hidden, or --launcher; docs/axTemplate/SPEC.md TP-1.2) runs on in
    # the background as they do, once its browser was opened, and holds the folder too. It is ended here and started
    # again, hidden, after the build, when it ran; the browser is a window the user closes.
    $templateLauncher = @(Get-CimInstance Win32_Process -Filter "Name = 'AxKit.exe'" |
        Where-Object { $_.ExecutablePath -eq $exe -and $_.CommandLine -match '\stemplate\s+--(hidden|launcher)(\s|$)' })
    foreach ($process in $templateLauncher) {
        Write-Host "Ending axTemplate's launcher (process $($process.ProcessId)), which holds the build folder; it starts again after the build."
        Stop-Process -Id $process.ProcessId -Force
        Wait-Process -Id $process.ProcessId -Timeout 10 -ErrorAction SilentlyContinue
    }

    # axHelp's conversation hides when it is closed and runs on (axChatCloud FR-9.6): an axChatCloud process no
    # window shows, with Claude Code under it and, when axKit Tools are on, their broker, another AxKit.exe of this
    # folder. Ending axHelp by force above leaves it running, unseen, and the build would then fail on files in use
    # (the user once had to restart the computer). So it is ended here with everything under it; Claude Code keeps
    # the conversation itself, and axHelp starts a window on it again at the next press of its key.
    $hidden = @(Get-CimInstance Win32_Process -Filter "Name = 'AxKit.exe'" |
        Where-Object { $_.ExecutablePath -eq $exe -and $_.CommandLine -match '\s--hide-on-close(\s|$)' })
    foreach ($process in $hidden) {
        Write-Host "Ending axHelp's conversation (process $($process.ProcessId)), which runs on hidden and holds the build folder."
        # taskkill's refusal (a process that ended meanwhile) is a line on the error stream, which Windows PowerShell
        # 5.1 turns into a terminating error under Stop once it is redirected: Continue for the one call. Its exit
        # code is said; what still holds the folder is asked and named below.
        $ErrorActionPreference = 'Continue'
        & taskkill.exe /PID $process.ProcessId /T /F 2>&1 | Out-Null
        $killed = $LASTEXITCODE
        $ErrorActionPreference = 'Stop'
        if ($killed -ne 0) { Write-Host "  taskkill ended with exit code $killed for process $($process.ProcessId)." }
        Wait-Process -Id $process.ProcessId -Timeout 10 -ErrorAction SilentlyContinue
    }

    # A broker of axKit Tools (AxKit.exe mcp) whose Claude Code has ended holds the folder for nobody: ended too.
    $brokers = @(Get-CimInstance Win32_Process -Filter "Name = 'AxKit.exe'" |
        Where-Object { $_.ExecutablePath -eq $exe -and $_.CommandLine -match '\smcp(\s|$)' -and -not (Get-Process -Id $_.ParentProcessId -ErrorAction SilentlyContinue) })
    foreach ($process in $brokers) {
        Write-Host "Ending a broker of axKit Tools left behind (process $($process.ProcessId))."
        Stop-Process -Id $process.ProcessId -Force -ErrorAction SilentlyContinue
        Wait-Process -Id $process.ProcessId -Timeout 10 -ErrorAction SilentlyContinue
    }

    # What still runs from this folder is a window the user has open, or a broker of a Claude Code that runs: the
    # build cannot replace files they hold. Said in one plain line each, in place of the compiler's wall of errors.
    $holding = @(Get-CimInstance Win32_Process -Filter "Name = 'AxKit.exe'" | Where-Object { $_.ExecutablePath -eq $exe })
    if ($holding.Count -gt 0) {
        Write-Host "axKit still runs from the folder the build writes into. Close these, then run again:"
        foreach ($process in $holding) {
            $words = ($process.CommandLine -replace '^"?[^"]*AxKit\.exe"?\s*', '').Trim()
            $what = if ($words -match '^mcp(\s|$)') { "the broker of axKit Tools for a Claude Code that is running (close that Claude Code)" }
                elseif ($words) { "the window started as: axkit $words" }
                else { 'an axKit window' }
            Write-Host "  process $($process.ProcessId): $what"
        }
        Write-Host "Or start what is already built, without building: .\run.ps1 -NoBuild"
        # The background apps ended above run again, from the build that is there: the hotkeys never stay dead.
        foreach ($verb in @($background | ForEach-Object Verb | Sort-Object -Unique)) {
            Start-Process -FilePath $exe -ArgumentList $verb, '--hidden' -WindowStyle Hidden
        }
        if ($templateLauncher.Count -gt 0) {
            Start-Process -FilePath $exe -ArgumentList 'template', '--hidden' -WindowStyle Hidden
        }
        Stop-Run 1
    }

    Write-Host "Building axKit..."
    dotnet build "$root\src\AxKit\AxKit.csproj" -c Debug -nologo -v q
    $built = $LASTEXITCODE
    # The compiler server ends with the build instead of idling for ten minutes on several hundred megabytes
    # (Directory.Build.rsp ends the MSBuild nodes).
    dotnet build-server shutdown | Out-Null
}
if (-not (Test-Path $exe)) {
    Write-Host "AxKit.exe was not found at $exe. Run without -NoBuild first."
    Stop-Run 1
}

# The background apps, axOpen, axClipboard and axHelp, run after every start from here, whether they ran before or not
# (asked 2026-11-15): each that is not running from this build is started hidden, so that its hotkey works and runs
# the code just built; after a failed build too, from the build that is there. The app being started itself is left
# to the lines below.
$runningVerbs = @(Get-CimInstance Win32_Process -Filter "Name = 'AxKit.exe'" |
    Where-Object { $_.ExecutablePath -eq $exe } |
    ForEach-Object { [regex]::Match($_.CommandLine, '\s(open|clipboard|help)(\s|$)').Groups[1].Value })
foreach ($verb in 'open', 'clipboard', 'help') {
    if ($verb -ne $App -and $runningVerbs -notcontains $verb) {
        Write-Host "Starting axKit $verb in the background, hidden."
        Start-Process -FilePath $exe -ArgumentList $verb, '--hidden' -WindowStyle Hidden
    }
}

# axTemplate's launcher, when the build ended it above: again from the build that is there. Not when axTemplate
# itself is being started, whose browser starts the launcher.
if (-not $NoBuild -and $templateLauncher.Count -gt 0 -and $App -ne 'template') {
    Write-Host "Starting axTemplate's launcher in the background, hidden."
    Start-Process -FilePath $exe -ArgumentList 'template', '--hidden' -WindowStyle Hidden
}

if (-not $NoBuild -and $built -ne 0) {
    Write-Host "Build failed."
    Stop-Run $built
}

$chatCloud = ($apps | Where-Object { $_.Constant -eq 'AxChatCloud' } | Select-Object -First 1).Verb
if ($App -ne $chatCloud) {
    $name = $chosen.Name
    # axDown without a file opens its tutorial, the guided tour with every Markdown structure to practise on.
    $down = ($apps | Where-Object { $_.Constant -eq 'AxDown' } | Select-Object -First 1).Verb
    if (-not $Path -and $App -eq $down) { $Path = Join-Path $root 'docs\axDown\tutorial.md' }
    # An app that opens nothing (Opens.Nothing in Dispatch.Apps) is started without the path.
    if ($Path -and $chosen.Opens -ne 'Nothing') {
        Write-Host "Starting $name on $Path"
        & $exe $App $Path
    } else {
        Write-Host "Starting $name"
        & $exe $App
    }
    exit $LASTEXITCODE
}

if (-not $Path) { $Path = (Get-Location).Path }
$Path = (Resolve-Path $Path).Path
Write-Host "Starting axChatCloud on $Path"
if ($New) {
    # A bare -- never reaches the app: PowerShell takes it as the end of the script's own parameters.
    & $exe $chatCloud $Path '--'
} elseif ($ClaudeArgs -and $ClaudeArgs.Count -gt 0) {
    & $exe $chatCloud $Path '--' @ClaudeArgs
} else {
    & $exe $chatCloud $Path
}
