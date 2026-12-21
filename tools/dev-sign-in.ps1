<#
.SYNOPSIS
  Starts the development build's background apps at sign-in on the development computer, or takes that away.

.DESCRIPTION
  The pitfall this script removes (the maintainer, 2026-12-20: after a restart of the computer Ctrl+Shift+Space did
  nothing, and axStart had to be opened through Windows): only an installed axKit puts itself into Windows' sign-in
  start (AxKit.Core SignInStart, which a development build never writes), and the development computer has no
  installed axKit, so after a sign-in no hotkey of axKit worked until run.ps1 had been run.

  Without an option it registers one task of Windows' Task Scheduler for each background app (axStart, axClip,
  axHelp and axTemplate's launcher), under the folder "AxKit development": each starts AxKit.exe <verb> --hidden at
  this user's own sign-in, from the Debug build that run.ps1 builds. A task and not a value under the Run key,
  since Windows starts a sign-in task with the session and does not hold it back behind the desktop's other startup
  programs. Each task runs at normal priority (a task's default is below normal), has no time limit (the default
  ends a task after three days) and runs only in this user's own session with this user's own rights: no
  administrator rights are asked for or needed. run.ps1 ends and starts these apps around a build as before; a
  second start of an app that runs ends by itself.

  -Remove takes the tasks away. -Status says how it stands and changes nothing. The tasks name the build folder of
  this checkout: after the checkout moved, run the script again. Nothing here is for a user's computer: the
  installed axKit and the Store's copy have their own sign-in start (docs/axStart/SPEC.md AS-1.3, docs/axKit/SPEC.md
  AX-13.4). Exit code 0, or 1 when a task could not be registered or the build is not there. The script stays ASCII.

.EXAMPLE
  .\tools\dev-sign-in.ps1
  .\tools\dev-sign-in.ps1 -Status
  .\tools\dev-sign-in.ps1 -Remove
#>
param(
    [switch]$Remove,
    [switch]$Status
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $root 'src\AxKit\bin\Debug\net10.0-windows\AxKit.exe'
$taskFolder = '\AxKit development\'
$apps = @(
    [pscustomobject]@{ Name = 'axStart'; Verb = 'start' },
    [pscustomobject]@{ Name = 'axClip'; Verb = 'clip' },
    [pscustomobject]@{ Name = 'axHelp'; Verb = 'help' },
    [pscustomobject]@{ Name = 'axTemplate'; Verb = 'template' }
)

function Get-DevSignInTask([string]$name) {
    Get-ScheduledTask -TaskPath $taskFolder -TaskName $name -ErrorAction SilentlyContinue
}

if ($Status) {
    foreach ($app in $apps) {
        $task = Get-DevSignInTask $app.Name
        if ($null -eq $task) {
            Write-Host "$($app.Name): not started at sign-in"
        }
        elseif ($task.Actions[0].Execute -ne $exe) {
            Write-Host "$($app.Name): started at sign-in from another folder than this checkout's build: run tools\dev-sign-in.ps1 again"
        }
        else {
            Write-Host "$($app.Name): started at sign-in ($($task.State))"
        }
    }
    exit 0
}

if ($Remove) {
    foreach ($app in $apps) {
        if ($null -ne (Get-DevSignInTask $app.Name)) {
            Unregister-ScheduledTask -TaskPath $taskFolder -TaskName $app.Name -Confirm:$false
            Write-Host "$($app.Name): no longer started at sign-in"
        }
    }
    exit 0
}

if (-not (Test-Path -LiteralPath $exe)) {
    Write-Host "The development build is not there: run .\run.ps1 once, then this script again."
    exit 1
}

$user = [Security.Principal.WindowsIdentity]::GetCurrent().Name
$failed = 0
foreach ($app in $apps) {
    try {
        $action = New-ScheduledTaskAction -Execute $exe -Argument "$($app.Verb) --hidden" -WorkingDirectory (Split-Path $exe -Parent)
        $trigger = New-ScheduledTaskTrigger -AtLogOn -User $user
        $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero) -Priority 4 -MultipleInstances IgnoreNew
        $principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Limited
        $null = Register-ScheduledTask -TaskPath $taskFolder -TaskName $app.Name -Action $action -Trigger $trigger -Settings $settings -Principal $principal -Force
        Write-Host "$($app.Name): started at sign-in from now on"
    }
    catch {
        # The message can name the account: only its kind is said.
        Write-Host "$($app.Name): the task could not be registered ($($_.Exception.GetType().Name))"
        $failed++
    }
}

if ($failed -gt 0) { exit 1 }
exit 0
