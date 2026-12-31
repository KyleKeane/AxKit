<#
.SYNOPSIS
  Measures where the time of a start goes: starts an app, or every app, on a desktop of its own several times and
  prints the first start and the median of the others from each start's line of times in its log (AX-1.7b).

.DESCRIPTION
  Every start that runs a window writes one line in its log once its message loop is idle for the first time: the
  milliseconds after the process started at each stage (main, prepared, host, logged, opening, made, loaded, shown,
  idle; docs/axKit/SPEC.md AX-1.7b, AxKit.Core/StartTimes). This script reads those lines.

  The program: -Exe names an AxKit.exe; otherwise src\AxKit is built in -Configuration (by default the Test build the
  window scripts play, tools\build-kind.ps1; Release, the shipped build's settings without the symbol, or Debug) into
  %TEMP%\axkit-work\start-time\<configuration>, again when that build is missing or older than the code under src.
  -Fresh builds into a new folder of its own instead, so that the first start is the first start of files nobody has
  read yet (what the antivirus and a cold disk cost shows as the first start against the second).

  The starts: every app of Dispatch.Apps (read from src\AxKit.Core\Dispatch.cs) or those named by verb or name, each
  -Times times (5 by default), one after the other, with no arguments, on the desktop axkit-start-time, never shown,
  with a test run's variables (AXKIT_AUTOMATION, AXKIT_HOME, AXKIT_NO_REAL_CLAUDE) in each process's own environment
  block: settings and logs in a scratch folder under %TEMP%\axkit-work\start-time, no sound played (a run's sounds are
  recorded, not played), no system-wide hotkey registered, no real Claude Code started. Each window is asked to close
  (WM_CLOSE) once its line is written, and ended by its process id after three seconds, with the processes it started;
  the script ends nothing else. A start without its line within -Limit seconds (30) is counted as missing. axChatCloud
  is given a folder of the run's own: with none it asks for one in Windows' folder picker and is never idle.

  The table: the app, the first start and the median of the others to the first idle, and the stage where the first
  start lost most against that median (the stage's own time: from the stage before it; main's is the time before the
  program's own code ran). -Stages adds every start's own times per stage, then the just-in-time compiler's ms and
  methods and the assemblies loaded (from the line), and how many files of the program's folder the process had
  mapped (the assemblies of axKit's own it loaded). -Hidden starts each app with --hidden, as Windows starts the
  background apps (axOpen, axClipboard, axHelp); their line has a dash for loaded and shown. The processors' load is printed before and
  after, since a build beside the run spoils its numbers. -Json leaves the table and the stages out and ends the output
  with one line of JSON (times, fresh, hidden, the load before and after, and for each app the first start, the median,
  the stage the first lost most at and by how many ms; null where there is none), which tools\measure.ps1 reads.
  Exit code 0, 1 when a start had no line, 2 when the build
  failed. The script stays ASCII and plays no sound.

.EXAMPLE
  .\tools\start-time.ps1
  .\tools\start-time.ps1 file -Times 3 -Fresh -Stages
  .\tools\start-time.ps1 file down -Configuration Debug

.ROLE
  Group: measure
  For: coordinator
  Example: .\tools\start-time.ps1 file -Times 3 -Fresh -Stages
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0, ValueFromRemainingArguments = $true)][string[]]$App = @(),
    [int]$Times = 5,
    [string]$Exe = '',
    [ValidateSet('Test', 'Release', 'Debug')][string]$Configuration,
    [switch]$Fresh,
    [switch]$Stages,
    [switch]$Hidden,
    [switch]$Json,
    [int]$Limit = 30
)

$ErrorActionPreference = 'Stop'

# The configuration when none is given: the Test build the window scripts play (tools\build-kind.ps1).
. (Join-Path $PSScriptRoot 'build-kind.ps1')
if (-not $Configuration) { $Configuration = Get-BuildKind 'play' }
$root = Split-Path -Parent $PSScriptRoot
$work = Join-Path $env:TEMP 'axkit-work\start-time'
$stageNames = @('main', 'prepared', 'host', 'logged', 'opening', 'made', 'loaded', 'shown', 'idle')

if (-not ('AxKitTools.StartDesktop' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace AxKitTools
{
    public static class StartDesktop
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct STARTUPINFO
        {
            public int cb;
            public string lpReserved;
            public string lpDesktop;
            public string lpTitle;
            public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
            public short wShowWindow, cbReserved2;
            public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_INFORMATION
        {
            public IntPtr hProcess, hThread;
            public int dwProcessId, dwThreadId;
        }

        private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, int flags, uint access, IntPtr security);

        [DllImport("user32.dll")]
        private static extern bool CloseDesktop(IntPtr desktop);

        [DllImport("user32.dll")]
        private static extern bool EnumDesktopWindows(IntPtr desktop, EnumWindowsProc callback, IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out int processId);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateProcess(string program, StringBuilder commandLine, IntPtr processSecurity, IntPtr threadSecurity, bool inherit, uint flags, IntPtr environment, string folder, ref STARTUPINFO start, out PROCESS_INFORMATION made);

        [DllImport("kernel32.dll")]
        private static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        public const string Name = "axkit-start-time";

        public static IntPtr Open()
        {
            const uint GenericAll = 0x10000000;
            return CreateDesktop(Name, IntPtr.Zero, IntPtr.Zero, 0, GenericAll, IntPtr.Zero);
        }

        public static void Close(IntPtr desktop)
        {
            CloseDesktop(desktop);
        }

        // The program started on the desktop with the environment block given (NAME=value, each ended by a null);
        // the process handle out, its id returned, 0 when it did not start.
        public static int Start(string commandLine, string folder, string environment, out IntPtr process)
        {
            process = IntPtr.Zero;
            STARTUPINFO start = new STARTUPINFO();
            start.cb = Marshal.SizeOf(typeof(STARTUPINFO));
            start.lpDesktop = Name;
            PROCESS_INFORMATION made;
            const uint UnicodeEnvironment = 0x400;
            IntPtr block = Marshal.StringToHGlobalUni(environment);
            try
            {
                if (!CreateProcess(null, new StringBuilder(commandLine), IntPtr.Zero, IntPtr.Zero, false, UnicodeEnvironment, block, folder, ref start, out made))
                {
                    return 0;
                }
            }
            finally
            {
                Marshal.FreeHGlobal(block);
            }

            CloseHandle(made.hThread);
            process = made.hProcess;
            return made.dwProcessId;
        }

        public static bool Ended(IntPtr process, int milliseconds)
        {
            return WaitForSingleObject(process, (uint)milliseconds) == 0;
        }

        public static void Release(IntPtr process)
        {
            CloseHandle(process);
        }

        // WM_CLOSE to every top-level window of the process on the desktop; how many were asked.
        public static int AskToClose(IntPtr desktop, int processId)
        {
            int asked = 0;
            EnumDesktopWindows(desktop, delegate (IntPtr window, IntPtr parameter)
            {
                int owner;
                GetWindowThreadProcessId(window, out owner);
                if (owner == processId)
                {
                    PostMessage(window, 0x0010, IntPtr.Zero, IntPtr.Zero);
                    asked++;
                }
                return true;
            }, IntPtr.Zero);
            return asked;
        }
    }
}
'@
}

function Get-Median([double[]]$Values) {
    if ($Values.Count -eq 0) { return $null }
    $sorted = [double[]]$Values.Clone()
    [Array]::Sort($sorted)
    $middle = [int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2 -eq 1) { return $sorted[$middle] }
    return ($sorted[$middle - 1] + $sorted[$middle]) / 2
}

function Get-Load {
    $loads = @(Get-CimInstance Win32_Processor | ForEach-Object { $_.LoadPercentage })
    return [int](($loads | Measure-Object -Average).Average)
}

# The stage times of one line: a dictionary stage -> ms, null for a dash.
function ConvertFrom-StageLine([string]$Text) {
    $marks = @{}
    foreach ($part in $Text.Split(';')[0].Split(',')) {
        $words = $part.Trim().Split(' ')
        if ($words.Count -eq 2) { $marks[$words[0]] = if ($words[1] -eq '-') { $null } else { [double]$words[1] } }
    }
    # After the stages: the compiler's time and methods, and the assemblies loaded, when the line has them.
    if ($Text -match 'jit (\d+) ms, (\d+) methods') { $marks['jit'] = [double]$Matches[1]; $marks['methods'] = [double]$Matches[2] }
    if ($Text -match 'assemblies (\d+)') { $marks['assemblies'] = [double]$Matches[1] }
    return $marks
}

# Each stage's own time: from the stage reached before it (main's from the process's start); null where not reached.
function Get-StageSpans($Marks) {
    $spans = [ordered]@{}
    $before = 0.0
    foreach ($stage in $stageNames) {
        $at = $Marks[$stage]
        if ($null -eq $at) { $spans[$stage] = $null; continue }
        $spans[$stage] = $at - $before
        $before = $at
    }
    return $spans
}

# The length of each log of the folder now: a start's line is looked for only after it, since Windows gives a process
# id again and an earlier start's line would answer for a later one.
function Get-LogLengths([string]$Folder) {
    $lengths = @{}
    if (Test-Path -LiteralPath $Folder) {
        foreach ($file in Get-ChildItem -LiteralPath $Folder -Filter *.log -File) { $lengths[$file.Name] = $file.Length }
    }
    return $lengths
}

# The text after the mark in any log of the folder, written after the lengths given, or null. Read with every sharing
# allowed: the window appends to its log while it is read, and a log it cannot open loses the line.
function Find-StageLine([string]$Folder, [string]$Mark, $Lengths) {
    if (-not (Test-Path -LiteralPath $Folder)) { return $null }
    foreach ($file in Get-ChildItem -LiteralPath $Folder -Filter *.log -File) {
        $stream = New-Object IO.FileStream($file.FullName, [IO.FileMode]::Open, [IO.FileAccess]::Read, ([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
        try {
            # A log rolled since (LogRoll) is shorter than before: read whole.
            if ($Lengths.ContainsKey($file.Name) -and $Lengths[$file.Name] -le $stream.Length) { [void]$stream.Seek($Lengths[$file.Name], [IO.SeekOrigin]::Begin) }
            $content = (New-Object IO.StreamReader($stream)).ReadToEnd()
        } finally {
            $stream.Dispose()
        }
        $at = $content.LastIndexOf($Mark)
        if ($at -ge 0) {
            $end = $content.IndexOf("`n", $at)
            if ($end -lt 0) { return $null }
            return $content.Substring($at + $Mark.Length, $end - $at - $Mark.Length).Trim()
        }
    }
    return $null
}

# The apps of Dispatch.Apps: each constant of a verb, AxFile = "file".
$dispatch = Get-Content -LiteralPath (Join-Path $root 'src\AxKit.Core\Dispatch.cs') -Raw
$all = @([regex]::Matches($dispatch, 'public const string Ax(\w+) = "([a-z]+)";') | ForEach-Object { [pscustomobject]@{ Name = 'ax' + $_.Groups[1].Value; Verb = $_.Groups[2].Value } })
$chosen = @($all)
if ($App.Count -gt 0) {
    $chosen = @()
    foreach ($word in $App) {
        $found = @($all | Where-Object { $_.Verb -eq $word -or $_.Name -eq $word })
        if ($found.Count -eq 0) { Write-Host "No app $word. The apps: $(($all | ForEach-Object { $_.Verb }) -join ', ')"; exit 2 }
        $chosen += $found[0]
    }
}

# The program.
if ($Exe) {
    if (-not (Test-Path -LiteralPath $Exe)) { "No AxKit.exe at $Exe." | & (Join-Path $PSScriptRoot 'redact.ps1'); exit 2 }
    $program = (Resolve-Path -LiteralPath $Exe).Path
} else {
    $folder = if ($Fresh) { Join-Path $work ('fresh-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)) } else { Join-Path $work $Configuration }
    $program = Join-Path $folder 'AxKit.exe'
    $sourceFiles = @(Get-ChildItem (Join-Path $root 'src') -Recurse -File -Include *.cs, *.csproj, *.json, *.resx | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
    $newest = ($sourceFiles | Measure-Object -Property LastWriteTimeUtc -Maximum).Maximum
    if ($Fresh -or -not (Test-Path -LiteralPath $program) -or (Get-Item -LiteralPath $program).LastWriteTimeUtc -lt $newest) {
        "Building AxKit ($Configuration) into $folder ..." | & (Join-Path $PSScriptRoot 'redact.ps1')
        & dotnet build (Join-Path $root 'src\AxKit') -c $Configuration -o $folder --nologo -v q 2>&1 | Where-Object { $_ -match ' error ' } | ForEach-Object { "$_" } | & (Join-Path $PSScriptRoot 'redact.ps1')
        $built = $LASTEXITCODE
        & dotnet build-server shutdown | Out-Null
        if ($built -ne 0 -or -not (Test-Path -LiteralPath $program)) { Write-Host 'AxKit did not build.'; exit 2 }
    }
}

# The run's folder and each start's environment block: this script's environment, the run's three variables added.
$home_ = Join-Path $work ('home-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Force -Path $home_ | Out-Null
$secret = ([Guid]::NewGuid().ToString('N') + [Guid]::NewGuid().ToString('N'))
$variables = @{}
foreach ($entry in Get-ChildItem env:) {
    if ($entry.Name -notlike 'AXKIT_*') { $variables[$entry.Name] = $entry.Value }
}
$variables['AXKIT_AUTOMATION'] = $secret
$variables['AXKIT_HOME'] = $home_
$variables['AXKIT_NO_REAL_CLAUDE'] = $home_
# Windows asks for the block sorted by name.
[string[]]$names = @($variables.Keys)
[Array]::Sort($names, [StringComparer]::OrdinalIgnoreCase)
$block = (($names | ForEach-Object { "$_=$($variables[$_])" }) -join [char]0) + [char]0 + [char]0
# What an app is started with beside its verb: axChatCloud with no folder asks for one in Windows' folder picker, a
# modal loop in which its message loop is never idle; it is given a folder of the run's own.
$chatFolder = Join-Path $home_ 'chat'
New-Item -ItemType Directory -Force -Path $chatFolder | Out-Null
$startArguments = @{ chatcloud = '"' + $chatFolder + '"' }
# AppPaths.LogsFolder of a run: the local application data folder is the run's folder itself.
$logs = Join-Path $home_ 'AxKit\logs'

$loadBefore = Get-Load
"Program: $program" | & (Join-Path $PSScriptRoot 'redact.ps1')
Write-Host "Processor load before: $loadBefore%"
$desktop = [AxKitTools.StartDesktop]::Open()
if ($desktop -eq [IntPtr]::Zero) { Write-Host 'No desktop of its own could be made: nothing is started on this one.'; exit 2 }

$results = New-Object System.Collections.Generic.List[object]
$missing = $false
try {
    foreach ($one in $chosen) {
        for ($start = 1; $start -le $Times; $start++) {
            $handle = [IntPtr]::Zero
            $line = '"' + $program + '" ' + $one.Verb
            if ($startArguments.ContainsKey($one.Verb)) { $line += ' ' + $startArguments[$one.Verb] }
            if ($Hidden) { $line += ' --hidden' }
            $before = Get-LogLengths $logs
            $id = [AxKitTools.StartDesktop]::Start($line, (Split-Path $program -Parent), $block, [ref]$handle)
            if ($id -eq 0) { Write-Host "$($one.Name): did not start."; $missing = $true; continue }
            $text = $null
            $until = (Get-Date).AddSeconds($Limit)
            $mark = "[$id] Start times in ms after the process started:"
            while ((Get-Date) -lt $until) {
                $text = Find-StageLine $logs $mark $before
                if ($text) { break }
                if ([AxKitTools.StartDesktop]::Ended($handle, 100)) {
                    # Ended before or as it wrote: one more look.
                    $text = Find-StageLine $logs $mark $before
                    break
                }
            }
            # How many files of the program's folder the process has mapped by its idle: the assemblies of axKit's own
            # that the start loaded (a single-file program maps none but itself).
            $own = $null
            try {
                $folderOfProgram = Split-Path $program -Parent
                $own = @((Get-Process -Id $id -ErrorAction Stop).Modules | Where-Object { $_.FileName -and (Split-Path $_.FileName -Parent) -eq $folderOfProgram }).Count
            } catch {
                $own = $null
            }
            # The processes it started, by id, read before it closes.
            $children = @(Get-CimInstance Win32_Process -Filter "ParentProcessId = $id" | ForEach-Object { [int]$_.ProcessId })
            [AxKitTools.StartDesktop]::AskToClose($desktop, $id) | Out-Null
            if (-not [AxKitTools.StartDesktop]::Ended($handle, 3000)) {
                & taskkill.exe /T /F /PID $id 2>&1 | Out-Null
                [AxKitTools.StartDesktop]::Ended($handle, 3000) | Out-Null
            }
            foreach ($child in $children) {
                if (Get-Process -Id $child -ErrorAction SilentlyContinue) { & taskkill.exe /T /F /PID $child 2>&1 | Out-Null }
            }
            [AxKitTools.StartDesktop]::Release($handle)
            if (-not $text) { Write-Host "$($one.Name) start $($start): no line of times within $Limit s."; $missing = $true; continue }
            $stageTimes = ConvertFrom-StageLine $text
            if ($null -ne $own) { $stageTimes['own'] = $own }
            $results.Add([pscustomobject]@{ App = $one.Name; Start = $start; Marks = $stageTimes; Spans = (Get-StageSpans $stageTimes) })
        }
    }
}
finally {
    [AxKitTools.StartDesktop]::Close($desktop)
}
$loadAfter = Get-Load

# The table.
if (-not $Json) {
    Write-Host ''
    Write-Host ('{0,-13} {1,8} {2,8}  {3}' -f 'App', 'First', 'Median', 'The first lost most at')
}
$jsonApps = New-Object System.Collections.Generic.List[object]
foreach ($one in $chosen) {
    $runs = @($results | Where-Object { $_.App -eq $one.Name })
    if ($runs.Count -eq 0) {
        if (-not $Json) { Write-Host ('{0,-13} {1,8}' -f $one.Name, 'none') }
        $jsonApps.Add([pscustomobject]@{ app = $one.Name; first = $null; median = $null; lostMostStage = $null; lostMostMs = $null })
        continue
    }
    $first = $runs | Where-Object { $_.Start -eq 1 } | Select-Object -First 1
    $others = @($runs | Where-Object { $_.Start -ne 1 })
    $firstIdle = if ($first) { $first.Marks['idle'] } else { $null }
    $median = Get-Median @($others | ForEach-Object { $_.Marks['idle'] } | Where-Object { $null -ne $_ })
    $worst = ''
    $worstStage = $null
    $worstGap = $null
    if ($first -and $others.Count -gt 0) {
        $gap = -1e9
        foreach ($stage in $stageNames) {
            $own = $first.Spans[$stage]
            $usual = Get-Median @($others | ForEach-Object { $_.Spans[$stage] } | Where-Object { $null -ne $_ })
            if ($null -ne $own -and $null -ne $usual -and ($own - $usual) -gt $gap) { $gap = $own - $usual; $worst = "$stage (+$([Math]::Round($gap)) ms)"; $worstStage = $stage; $worstGap = [Math]::Round($gap) }
        }
    }
    if (-not $Json) {
        Write-Host ('{0,-13} {1,8} {2,8}  {3}' -f $one.Name, $(if ($null -ne $firstIdle) { [Math]::Round($firstIdle) } else { '-' }), $(if ($null -ne $median) { [Math]::Round($median) } else { '-' }), $worst)
    }
    $jsonApps.Add([pscustomobject]@{
            app = $one.Name
            first = $(if ($null -ne $firstIdle) { [Math]::Round($firstIdle) } else { $null })
            median = $(if ($null -ne $median) { [Math]::Round($median) } else { $null })
            lostMostStage = $worstStage
            lostMostMs = $worstGap
        })
}

if ($Stages -and -not $Json) {
    Write-Host ''
    Write-Host ('Each stage''s own ms: ' + ($stageNames -join ', ') + '; then the compiler''s ms and methods, the assemblies loaded, and the files of the program''s folder mapped')
    foreach ($run in $results) {
        $cells = $stageNames | ForEach-Object { if ($null -ne $run.Spans[$_]) { [Math]::Round($run.Spans[$_]) } else { '-' } }
        $more = @('jit', 'methods', 'assemblies', 'own') | ForEach-Object { if ($run.Marks.ContainsKey($_)) { $run.Marks[$_] } else { '-' } }
        Write-Host ('{0,-13} {1,2}: {2}; {3}' -f $run.App, $run.Start, ($cells -join ' '), ($more -join ' '))
    }
}

Write-Host ''
Write-Host "Processor load after: $loadAfter%"
Remove-Item -LiteralPath $home_ -Recurse -Force -ErrorAction SilentlyContinue
if ($Json) {
    # One line, the last of the output: the table is left out, and tools\measure.ps1 reads it.
    $report = [pscustomobject]@{ times = $Times; fresh = [bool]$Fresh; hidden = [bool]$Hidden; loadBefore = $loadBefore; loadAfter = $loadAfter; apps = $jsonApps.ToArray() }
    Write-Output (ConvertTo-Json -InputObject $report -Depth 4 -Compress)
}
if ($missing) { exit 1 }
exit 0
