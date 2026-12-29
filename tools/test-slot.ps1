<#
.SYNOPSIS
  The computer's test-run slots: how many test runs go on at once, the wait for a lock among several, and the
  holder files that say who holds each lock. One way, for test.ps1, tools\planted-faults.ps1 and tools\slots.ps1.

.DESCRIPTION
  Dot-source it. $testRuns is the number of test runs that go on at once on the computer, each holding one of that
  many named system mutexes, AxKit.TestRun.1 and on (Get-TestSlotName; a counted lock, a semaphore, would keep the
  count of a run that was ended; Windows gives a mutex back, abandoned, when its holder dies). The number is
  tools\AxAutomate\RunLock.cs's TestRuns, with its measured reason there; FrontTests holds this file to it.
  $windowRunLock is the name of the window runner's lock (RunLock.cs's Name), for tools\slots.ps1 alone: a test run
  never takes it.

  Wait-AnyLock <locks> <limit> [<names>] [<holder>] waits for any of the locks for at most the limit, and gives the
  index of the lock taken, or -1 when none was free within it; a lock left by a run that was ended (an abandoned
  mutex) is the caller's. Given the locks' names, a wait with a limit says once, in one line, whom it waits for; given
  a holder too (New-LockHolder <who> <where>), the lock taken gets its holder file.

  The holder file (since 2026-12-25): while a lock is held, %TEMP%\axkit-locks\<the lock's name>.json says who holds
  it (the script or command), from which worktree or checkout folder, the process id and since when (UTC, ISO 8601).
  It is information only, never the lock itself: the mutex alone decides, so a file a crash left behind blocks no
  one. It is written whole (a temporary file, then moved over the old one) and only by the lock's holder, and taken
  away by it before the lock is let go (Remove-LockHolder, which leaves a file of another process alone). A file
  whose process has ended, or whose process id now belongs to a process started after it, is stale (Read-LockHolder).
  The folder is the temporary folder's, as the locks are the user's and last no longer than a run; RunLock.cs writes
  its own lock's file the same way, in the same folder (HolderFolder). Any error of the file is swallowed: a run never
  stops for its holder file.

  Test-LockFree <name> says whether a lock is free now: taken without waiting and given back at once; an abandoned one
  is free too. tools\slots.ps1 and tools\wave.ps1 ask it.

  Until 2026-12-23 test.ps1 and tools\planted-faults.ps1 each kept a copy of the wait, and the second typed the count
  where no test read it; until 2026-12-26 slots.ps1 and wave.ps1 each kept a copy of Test-LockFree. The script stays
  ASCII.

  Get-LocksInFlight [<own names>] counts the locks held at this moment, the test slots and the window lock, its own
  aside, each tried without waiting (Test-LockFree). Since 2026-12-29 only tools\window-passes.ps1 -Run asks it, for
  the inFlight of its line of times, which nothing reads any more (the queue page of tools\times.ps1 left with the
  queue trial); test.ps1 and tools\run-scripts.ps1 no longer write it. It stays while window-passes.ps1 calls it.

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\test-slot.ps1
#>

$testRuns = 2
$windowRunLock = 'AxKit.AxAutomate.WindowRun'
$lockHolderFolder = Join-Path ([IO.Path]::GetTempPath()) 'axkit-locks'

function Get-TestSlotName([int]$Number) {
    return 'AxKit.TestRun.' + $Number
}

# Whether a lock is free now: taken without waiting and given back at once. An abandoned one (its holder ended
# without letting it go) is free too, and this wait owns it until it gives it back.
function Test-LockFree([string]$LockName) {
    $mutex = New-Object System.Threading.Mutex($false, $LockName)
    try {
        $free = $false
        try {
            $free = $mutex.WaitOne(0)
        } catch {
            $abandoned = if ($_.Exception -is [System.Threading.AbandonedMutexException]) { $_.Exception } else { $_.Exception.InnerException }
            if ($abandoned -isnot [System.Threading.AbandonedMutexException]) { throw }
            $free = $true
        }
        if ($free) { $mutex.ReleaseMutex() }
        return $free
    } finally {
        $mutex.Dispose()
    }
}

# How many locks are held at this moment, the names given aside (the caller's own): the test slots and the window
# lock, each tried without waiting as Test-LockFree does: the inFlight of a window pass's line of times
# (tools\window-passes.ps1, tools\time-log.ps1).
function Get-LocksInFlight([string[]]$OwnNames = @()) {
    $held = 0
    foreach ($lockName in (@(1..$testRuns | ForEach-Object { Get-TestSlotName $_ }) + @($windowRunLock))) {
        if ($OwnNames -contains $lockName) { continue }
        if (-not (Test-LockFree $lockName)) { $held++ }
    }
    return $held
}

# Who a holder is, for its file: the script or command and the folder it runs from (a worktree or the checkout).
function New-LockHolder([string]$Who, [string]$Where) {
    return [pscustomobject]@{ who = $Who; where = $Where }
}

# A script's name with the parameters it was given, as a holder's "who": test.ps1 -Only AxKit -Class GuardTests.
function Format-HolderCommand([string]$Script, $Bound) {
    $words = @($Script)
    foreach ($key in @($Bound.Keys)) {
        $value = $Bound[$key]
        if ($value -is [System.Management.Automation.SwitchParameter]) {
            if ($value.IsPresent) { $words += "-$key" }
        } elseif ($value -is [array]) {
            if ($value.Count -gt 0) { $words += "-$key $($value -join ',')" }
        } elseif ("$value" -ne '') {
            $words += "-$key $value"
        }
    }
    return ($words -join ' ')
}

function Get-LockHolderPath([string]$Name) {
    return (Join-Path $lockHolderFolder ($Name + '.json'))
}

# The holder file of a lock this process has just taken, written whole: a temporary file, then moved over the old.
function Write-LockHolder([string]$Name, $Holder) {
    $temporary = $null
    try {
        [void][IO.Directory]::CreateDirectory($lockHolderFolder)
        $path = Get-LockHolderPath $Name
        $temporary = $path + '.' + $PID + '.tmp'
        $since = [DateTime]::UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", [Globalization.CultureInfo]::InvariantCulture)
        $text = [ordered]@{ lock = $Name; who = $Holder.who; where = $Holder.where; process = $PID; since = $since } | ConvertTo-Json
        [IO.File]::WriteAllText($temporary, $text, (New-Object System.Text.UTF8Encoding($false)))
        # No backup file: PowerShell would pass a bare $null as an empty name, which Replace refuses.
        if ([IO.File]::Exists($path)) { [IO.File]::Replace($temporary, $path, [NullString]::Value) } else { [IO.File]::Move($temporary, $path) }
    } catch {
        if ($temporary) { Remove-Item -LiteralPath $temporary -ErrorAction SilentlyContinue }
    }
}

# The holder file taken away by its own process, before the lock is let go; another process's file is left alone.
function Remove-LockHolder([string]$Name) {
    try {
        $path = Get-LockHolderPath $Name
        if (-not [IO.File]::Exists($path)) { return }
        $held = [IO.File]::ReadAllText($path) | ConvertFrom-Json
        if ([int]$held.process -eq $PID) { [IO.File]::Delete($path) }
    } catch {
    }
}

# What a lock's holder file says, or $null when there is none or it cannot be read: who, where, process, since, and
# stale when its process has ended or its process id now names a process started after the file.
function Read-LockHolder([string]$Name) {
    $path = Get-LockHolderPath $Name
    if (-not [IO.File]::Exists($path)) { return $null }
    try {
        $held = [IO.File]::ReadAllText($path) | ConvertFrom-Json
        $process = Get-Process -Id ([int]$held.process) -ErrorAction SilentlyContinue
        $stale = $true
        if ($null -ne $process) {
            $stale = $false
            try {
                $since = if ($held.since -is [DateTime]) { $held.since.ToUniversalTime() } else {
                    [DateTime]::Parse([string]$held.since, [Globalization.CultureInfo]::InvariantCulture, ([Globalization.DateTimeStyles]::AdjustToUniversal -bor [Globalization.DateTimeStyles]::AssumeUniversal))
                }
                $stale = $process.StartTime.ToUniversalTime() -gt $since.AddSeconds(1)
            } catch {
                # A process whose start time cannot be read (another account's) is taken as the holder.
                $stale = $false
            }
        }
        $sinceText = if ($held.since -is [DateTime]) { $held.since.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", [Globalization.CultureInfo]::InvariantCulture) } else { [string]$held.since }
        return [pscustomobject]@{ who = [string]$held.who; where = [string]$held.where; process = [int]$held.process; since = $sinceText; stale = $stale }
    } catch {
        return $null
    }
}

# One holder in words: "test.ps1 -Only AxKit, from agent-one, process 1234, since 2026-12-25T10:00:00Z". The folder
# is named by its last part alone, so that no account's path is printed.
function Format-LockHolder($Holder) {
    $from = if ($Holder.where) { Split-Path -Leaf $Holder.where } else { 'an unknown folder' }
    return "$($Holder.who), from $from, process $($Holder.process), since $($Holder.since)"
}

# What is known of a lock that is held, in words after its name: by whom, or that no holder file says.
function Get-HeldLockWords([string]$Name) {
    $holder = Read-LockHolder $Name
    if ($null -eq $holder) { return 'held by a run that keeps no holder file' }
    if ($holder.stale) { return "held; its holder file is stale ($(Format-LockHolder $holder), whose process has ended)" }
    return "held by $(Format-LockHolder $holder)"
}

function Wait-AnyLock([System.Threading.Mutex[]]$Locks, [TimeSpan]$Limit, [string[]]$Names = @(), $Holder = $null) {
    if ($Limit -gt [TimeSpan]::Zero -and $Names.Count -eq $Locks.Count) {
        $whom = @($Names | ForEach-Object { "$_ $(Get-HeldLockWords $_)" })
        Write-Host "Waiting for: $($whom -join '; ')."
    }
    $at = -1
    try {
        $at = [System.Threading.WaitHandle]::WaitAny($Locks, $Limit)
        if ($at -eq [System.Threading.WaitHandle]::WaitTimeout) { $at = -1 }
    } catch {
        $abandoned = if ($_.Exception -is [System.Threading.AbandonedMutexException]) { $_.Exception } else { $_.Exception.InnerException }
        if ($abandoned -isnot [System.Threading.AbandonedMutexException]) { throw }
        $at = $abandoned.MutexIndex
    }
    if ($at -ge 0 -and $null -ne $Holder -and $Names.Count -eq $Locks.Count) { Write-LockHolder $Names[$at] $Holder }
    return $at
}
