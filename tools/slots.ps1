<#
.SYNOPSIS
Prints each test-run slot and the window runner's lock, one line each: free, or held by whom, from which folder,
since when, and a holder file left by a process that has ended as stale.

.DESCRIPTION
The locks are named system mutexes (tools\test-slot.ps1, tools\AxAutomate\RunLock.cs): the computer's test-run
slots, AxKit.TestRun.1 and on, which test.ps1 and tools\planted-faults.ps1 take, and the window runner's lock, which
every window run and a pass with NVDA take (a pass with NVDA takes every slot too). Each holder keeps a small file
while it holds its lock, %TEMP%\axkit-locks\<the lock's name>.json, with who holds it, from which worktree or
checkout, its process id and since when (UTC).

The mutex alone says whether a lock is held: this script tries each one without waiting and, when it was free, gives
it back at once. The file then says by whom. A line is one of:
  <lock>: free
  <lock>: free; a stale holder file names <who>, from <folder>, process <id>, since <time>
  <lock>: held by <who>, from <folder>, process <id>, since <time>
  <lock>: held by a run that keeps no holder file
  <lock>: held; its holder file is stale (...)
A file is stale when its process has ended, or its process id now names a later process; a crash leaves one behind
and it blocks no one. The folder is named by its last part alone (a worktree's name, or the checkout's). The script
changes nothing and always ends with 0; it runs in Windows PowerShell 5.1.

.EXAMPLE
  .\tools\slots.ps1

.ROLE
  Group: find
  For: builder, coordinator
  Example: .\tools\slots.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'test-slot.ps1')

$lockNames = @(1..$testRuns | ForEach-Object { Get-TestSlotName $_ }) + @($windowRunLock)
foreach ($lockName in $lockNames) {
    if (Test-LockFree $lockName) {
        $holder = Read-LockHolder $lockName
        if ($null -eq $holder) {
            "${lockName}: free"
        } else {
            "${lockName}: free; a stale holder file names $(Format-LockHolder $holder)"
        }
    } else {
        "${lockName}: $(Get-HeldLockWords $lockName)"
    }
}
exit 0
