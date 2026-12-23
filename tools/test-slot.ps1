<#
.SYNOPSIS
  The computer's test-run slots: how many test runs go on at once, and the wait for a lock among several. One way,
  for test.ps1 and tools\planted-faults.ps1.

.DESCRIPTION
  Dot-source it. $testRuns is the number of test runs that go on at once on the computer, each holding one of that
  many named system mutexes, AxKit.TestRun.1 and on (a counted lock, a semaphore, would keep the count of a run that
  was ended; Windows gives a mutex back, abandoned, when its holder dies). The number is tools\AxAutomate\RunLock.cs's
  TestRuns, with its measured reason there; FrontTests holds this file to it.

  Wait-AnyLock <locks> <limit> waits for any of the locks for at most the limit, and gives the index of the lock
  taken, or -1 when none was free within it; a lock left by a run that was ended (an abandoned mutex) is the caller's.

  Until 2026-12-23 test.ps1 and tools\planted-faults.ps1 each kept a copy of the wait, and the second typed the count
  where no test read it. The script stays ASCII.

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\test-slot.ps1
#>

$testRuns = 2

function Wait-AnyLock([System.Threading.Mutex[]]$Locks, [TimeSpan]$Limit) {
    try {
        $at = [System.Threading.WaitHandle]::WaitAny($Locks, $Limit)
        if ($at -eq [System.Threading.WaitHandle]::WaitTimeout) { return -1 }
        return $at
    } catch {
        $abandoned = if ($_.Exception -is [System.Threading.AbandonedMutexException]) { $_.Exception } else { $_.Exception.InnerException }
        if ($abandoned -is [System.Threading.AbandonedMutexException]) { return $abandoned.MutexIndex }
        throw
    }
}
