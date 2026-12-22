<#
.SYNOPSIS
Invoke-OnOwnDesktop, for the scripts that run the tests: a program started on a desktop of its own, so that no window
it or its children make can take the front from the window the user works in.

.DESCRIPTION
Dot-source it: . (Join-Path $PSScriptRoot 'own-desktop.ps1')

Found 2026-12-16 in the log of the maintainer's own window ("Deactivated: testhost has the front"): a test that makes
a window and gives one of its controls the focus put the test program's window in front for a moment, and when it
ended Windows gave the front back, which NVDA reads as a window arriving: its title and its place, heard with nobody
at the keyboard, many times in an hour of test runs. No test shows a window on purpose, and no rule held that none
would by accident. A program started on another desktop cannot do it at all: its windows, and those of every program
it starts (the test host, the stand-ins), live on that desktop, which is never shown. The window scripts have run
that way from the start (tools\AxAutomate); this gives the test projects the same.

  Invoke-OnOwnDesktop dotnet test <project> --configuration Release ...

The program's output comes back line by line as it is written, as the function's output, and its exit code is in
$LASTEXITCODE afterwards, as after the program itself. When Windows gives no desktop (a session without one), the
program runs where the script runs, and one line says so. The desktop is named axkit-testrun-<the script's process id>,
one for each run, since two test runs on one desktop take the front from each other's windows; it is closed when the
program has ended; a run that is interrupted ends the program and what it started.

The script stays ASCII.

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\own-desktop.ps1
#>

if (-not ('AxKitTools.OwnDesktop' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace AxKitTools
{
    public sealed class DesktopRun
    {
        public IntPtr Process;
        public IntPtr Desktop;
        public int Id;
    }

    public static class OwnDesktop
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

        [StructLayout(LayoutKind.Sequential)]
        private struct SECURITY_ATTRIBUTES
        {
            public int nLength;
            public IntPtr lpSecurityDescriptor;
            public bool bInheritHandle;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, int flags, uint access, IntPtr security);

        [DllImport("user32.dll")]
        private static extern bool CloseDesktop(IntPtr desktop);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateFile(string name, uint access, uint share, ref SECURITY_ATTRIBUTES security, uint creation, uint flags, IntPtr template);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool CreateProcess(string program, StringBuilder commandLine, IntPtr processSecurity, IntPtr threadSecurity, bool inherit, uint flags, IntPtr environment, string folder, ref STARTUPINFO start, out PROCESS_INFORMATION made);

        [DllImport("kernel32.dll")]
        private static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);

        [DllImport("kernel32.dll")]
        private static extern bool GetExitCodeProcess(IntPtr handle, out uint code);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        // A desktop for each script that starts tests, by its process id: two test runs on one desktop took the front
        // from each other's windows, and a test of how a window is brought to the front failed (measured 2026-12-20,
        // HotkeyFirstShowingTests, in one of two runs at once; it passed alone). The window runner's desktops are
        // named axkit-tests-<id>, this one apart from them.
        private static readonly string Name = "axkit-testrun-" + System.Diagnostics.Process.GetCurrentProcess().Id;

        // The program started on the desktop, its output and its errors written to the file; null when Windows gives
        // no desktop or does not start the program.
        public static DesktopRun Start(string commandLine, string folder, string outputFile)
        {
            const uint GenericAll = 0x10000000;
            IntPtr desktop = CreateDesktop(Name, IntPtr.Zero, IntPtr.Zero, 0, GenericAll, IntPtr.Zero);
            if (desktop == IntPtr.Zero)
            {
                return null;
            }

            SECURITY_ATTRIBUTES inherited = new SECURITY_ATTRIBUTES();
            inherited.nLength = Marshal.SizeOf(typeof(SECURITY_ATTRIBUTES));
            inherited.bInheritHandle = true;
            const uint GenericWrite = 0x40000000, ShareReadWriteDelete = 7, CreateAlways = 2, Normal = 0x80;
            IntPtr output = CreateFile(outputFile, GenericWrite, ShareReadWriteDelete, ref inherited, CreateAlways, Normal, IntPtr.Zero);
            if (output == new IntPtr(-1))
            {
                CloseDesktop(desktop);
                return null;
            }

            STARTUPINFO start = new STARTUPINFO();
            start.cb = Marshal.SizeOf(typeof(STARTUPINFO));
            // The desktop's name alone: Windows takes the window station the script runs in.
            start.lpDesktop = Name;
            const int UseStdHandles = 0x100;
            start.dwFlags = UseStdHandles;
            start.hStdOutput = output;
            start.hStdError = output;
            PROCESS_INFORMATION made;
            const uint NoWindow = 0x08000000;
            bool started = CreateProcess(null, new StringBuilder(commandLine), IntPtr.Zero, IntPtr.Zero, true, NoWindow, IntPtr.Zero, folder, ref start, out made);
            CloseHandle(output);
            if (!started)
            {
                CloseDesktop(desktop);
                return null;
            }

            CloseHandle(made.hThread);
            DesktopRun run = new DesktopRun();
            run.Process = made.hProcess;
            run.Desktop = desktop;
            run.Id = made.dwProcessId;
            return run;
        }

        public static bool Ended(DesktopRun run, int milliseconds)
        {
            return WaitForSingleObject(run.Process, (uint)milliseconds) == 0;
        }

        public static int ExitCode(DesktopRun run)
        {
            uint code;
            GetExitCodeProcess(run.Process, out code);
            return (int)code;
        }

        public static void Close(DesktopRun run)
        {
            CloseHandle(run.Process);
            CloseDesktop(run.Desktop);
        }
    }
}
'@
}

# One argument as a program's command line takes it: in quotes when it holds a space or a quote, a quote escaped.
function ConvertTo-CommandLineArgument([string]$Argument) {
    if ($Argument -notmatch '[\s"]' -and $Argument.Length -gt 0) { return $Argument }
    return '"' + ($Argument -replace '(\\*)"', '$1$1\"' -replace '(\\+)$', '$1$1') + '"'
}

# The program and its arguments, run on the desktop of its own; its lines are the output, its exit code $LASTEXITCODE.
function Invoke-OnOwnDesktop {
    $words = @($args | ForEach-Object { "$_" })
    $found = Get-Command $words[0] -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    $program = if ($found) { $found.Source } else { $words[0] }
    $line = (@($program) + @($words | Select-Object -Skip 1) | ForEach-Object { ConvertTo-CommandLineArgument $_ }) -join ' '
    $file = Join-Path ([IO.Path]::GetTempPath()) ('axkit-own-desktop-' + [Guid]::NewGuid().ToString('N') + '.txt')
    $run = [AxKitTools.OwnDesktop]::Start($line, (Get-Location).Path, $file)
    if ($null -eq $run) {
        Write-Host 'No desktop of its own could be made: the program runs on this one.'
        $rest = @($words | Select-Object -Skip 1)
        & $words[0] @rest
        return
    }

    $ended = $false
    $reader = $null
    try {
        $stream = New-Object IO.FileStream($file, [IO.FileMode]::Open, [IO.FileAccess]::Read, ([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
        $reader = New-Object IO.StreamReader($stream, (New-Object Text.UTF8Encoding($false)))
        $pending = ''
        while ($true) {
            $ended = [AxKitTools.OwnDesktop]::Ended($run, 200)
            # Whole lines only: the end of the text read may be half a line the program is still writing.
            $pending += $reader.ReadToEnd()
            $at = $pending.LastIndexOf("`n")
            if ($at -ge 0) {
                foreach ($one in $pending.Substring(0, $at).Split("`n")) { Write-Output $one.TrimEnd("`r") }
                $pending = $pending.Substring($at + 1)
            }
            if ($ended) { break }
        }
        if ($pending.Length -gt 0) { Write-Output $pending.TrimEnd("`r") }
        $global:LASTEXITCODE = [AxKitTools.OwnDesktop]::ExitCode($run)
    }
    finally {
        if (-not $ended) {
            # Interrupted: the program and everything it started end with the script.
            & taskkill.exe /T /F /PID $run.Id 2>&1 | Out-Null
        }
        if ($reader) { $reader.Dispose() }
        [AxKitTools.OwnDesktop]::Close($run)
        Remove-Item -LiteralPath $file -ErrorAction SilentlyContinue
    }
}
