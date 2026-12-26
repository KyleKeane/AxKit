<#
.SYNOPSIS
  Counts every form a first start shows by itself: starts each app on a fresh profile on a desktop of its own, reads
  each notice or question that comes before the user does anything, answers it with the answer that agrees to
  nothing, and prints the count; a second pass on the profile the first left shows what is asked again.

.DESCRIPTION
  For every app of Dispatch.Apps (read from src\AxKit.Core\Dispatch.cs), or those named by verb or name: a fresh
  profile folder, %TEMP%\axkit-work\first-start\<verb> (emptied at the start of a run, never the real profile), the
  app started with no arguments on the desktop axkit-first-start, never shown, with a test run's variables
  (AXKIT_AUTOMATION, AXKIT_HOME, AXKIT_NO_REAL_CLAUDE) in the process's own environment block: no sound played (a
  run's sounds are recorded, not played), no system-wide hotkey registered, no real Claude Code started. The window is
  read through its automation channel (docs/axKit/automation.md, state, focus, list, keys): for each form, in order,
  its title, its whole text, its answers in order (a notice's buttons by Tab, a question of the control area by its
  list) with the one the focus starts on, and its kind (consent, reminder, question, update, error;
  tools\first-start-rows.ps1). It answers each with the first answer whose words decline (No, Not now, Later,
  Cancel, Close), never a yes, after the notice's hold has passed; a form with no such answer is left as it is and
  the app's reading stops there, said. The app is done when no form shows for -Quiet seconds (4), then closed
  (WM_CLOSE) and ended by its process id with the processes it started. Then the second pass, the same on the
  profiles the first pass left. axChatCloud is given a folder of the run's own, as tools\start-time.ps1 gives it.

  The program: -Exe names an AxKit.exe; otherwise src\AxKit is built in the Test build (tools\build-kind.ps1) into
  %TEMP%\axkit-work\first-start\build-<the checkout's folder name>, again when it is missing or older than the code under src.

  The output: a page printed (each form, then the count by app and kind for each pass, and the forms that start on
  an answer that agrees) and one JSON file, %TEMP%\axkit-work\first-start-<yyyyMMdd-HHmm>.json; nothing is kept in
  the repository. Exit code 0, 1 when an app did not start, its channel did not answer or its pipe was refused, 2 when the build failed.
  ASCII, no sound. The pipe is held to UserPipe.Connect's check (security rule SR-30): connected with Identification
  only, and used only when this user owns it and its label is not below Medium integrity, else let go with nothing
  written. The check is written again in the script's own C# (ConnectOwn), since Windows PowerShell 5.1 runs on .NET
  Framework and cannot load AxKit.Core, built for .NET 10. A tool of this kind because the channel is plain JSON lines on a named pipe that Windows
  PowerShell reaches as it is, and the desktop of its own is tools\start-time.ps1's; tools\AxAutomate plays scripts,
  whose steps cannot loop until no form is left.

.EXAMPLE
  .\tools\first-start.ps1
  .\tools\first-start.ps1 file down -Passes 1

.ROLE
  Group: measure
  For: coordinator
  Example: .\tools\first-start.ps1 file down -Passes 1
#>
param(
    [Parameter(Position = 0, ValueFromRemainingArguments = $true)][string[]]$App = @(),
    [string]$Exe = '',
    [ValidateRange(1, 2)][int]$Passes = 2,
    [int]$Quiet = 4,
    [int]$Limit = 30
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'first-start-rows.ps1')
# The program is built in the Test build, the one the window scripts play (tools\build-kind.ps1).
. (Join-Path $PSScriptRoot 'build-kind.ps1')
$work = Join-Path $env:TEMP 'axkit-work\first-start'

if (-not ('AxKitTools.FirstStartDesktop' -as [type])) {
    Add-Type -ReferencedAssemblies System.Core -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace AxKitTools
{
    public static class FirstStartDesktop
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

        public const string Name = "axkit-first-start";

        public static IntPtr Open()
        {
            const uint GenericAll = 0x10000000;
            return CreateDesktop(Name, IntPtr.Zero, IntPtr.Zero, 0, GenericAll, IntPtr.Zero);
        }

        public static void Close(IntPtr desktop)
        {
            CloseDesktop(desktop);
        }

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

        [DllImport("advapi32.dll")]
        private static extern uint GetSecurityInfo(IntPtr handle, int objectType, uint information, IntPtr owner, IntPtr group, IntPtr dacl, out IntPtr sacl, out IntPtr descriptor);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memory);

        // UserPipe.Connect's check, written again for Windows PowerShell 5.1, which cannot load AxKit.Core (.NET 10):
        // the pipe connected with Identification only, and given only when this user owns it and its label is not
        // below Medium integrity; null otherwise, with nothing written to it. It throws as Connect does when the pipe is
        // not there in time.
        public static System.IO.Pipes.NamedPipeClientStream ConnectOwn(string name, int timeoutMs)
        {
            var pipe = new System.IO.Pipes.NamedPipeClientStream(".", name, System.IO.Pipes.PipeDirection.InOut, System.IO.Pipes.PipeOptions.None, System.Security.Principal.TokenImpersonationLevel.Identification);
            try
            {
                pipe.Connect(timeoutMs);
                var served = pipe.GetAccessControl().GetOwner(typeof(System.Security.Principal.SecurityIdentifier)) as System.Security.Principal.SecurityIdentifier;
                var user = System.Security.Principal.WindowsIdentity.GetCurrent().User;
                if (served != null && served == user && IntegrityOf(pipe) >= 0x2000)
                {
                    return pipe;
                }

                pipe.Dispose();
                return null;
            }
            catch
            {
                pipe.Dispose();
                throw;
            }
        }

        // The pipe's integrity by its mandatory label, as UserPipe.IntegrityOf reads it: Medium for no label, 0 when it
        // cannot be read.
        private static int IntegrityOf(System.IO.Pipes.PipeStream pipe)
        {
            IntPtr sacl, descriptor;
            if (GetSecurityInfo(pipe.SafePipeHandle.DangerousGetHandle(), 6, 0x10, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, out sacl, out descriptor) != 0)
            {
                return 0;
            }

            try
            {
                if (sacl == IntPtr.Zero)
                {
                    return 0x2000;
                }

                int count = Marshal.ReadInt16(sacl, 4);
                IntPtr entry = sacl + 8;
                for (int i = 0; i < count; i++)
                {
                    byte type = Marshal.ReadByte(entry);
                    byte flags = Marshal.ReadByte(entry, 1);
                    if (type == 0x11 && (flags & 0x08) == 0)
                    {
                        IntPtr sid = entry + 8;
                        byte parts = Marshal.ReadByte(sid, 1);
                        return parts == 0 ? 0 : Marshal.ReadInt32(sid, 8 + (4 * (parts - 1)));
                    }

                    entry += (ushort)Marshal.ReadInt16(entry, 2);
                }

                return 0x2000;
            }
            finally
            {
                LocalFree(descriptor);
            }
        }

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

# The window's channel: the pipe opened, its owner and label checked as UserPipe.Connect checks them (SR-30), the
# secret proved, one command a line, one JSON answer a line. A pipe of the right name that another account or a Low
# process serves is let go with nothing written to it, the secret included.
function Open-Channel([int]$ProcessId, [string]$Secret, [IntPtr]$Handle) {
    $until = (Get-Date).AddSeconds($Limit)
    while ((Get-Date) -lt $until) {
        if ([AxKitTools.FirstStartDesktop]::Ended($Handle, 0)) { return $null }
        try {
            $pipe = [AxKitTools.FirstStartDesktop]::ConnectOwn("axkit-auto-$ProcessId", 500)
        } catch {
            Start-Sleep -Milliseconds 300
            continue
        }
        if ($null -eq $pipe) { return 'refused' }
        $utf8 = New-Object System.Text.UTF8Encoding($false)
        $reader = New-Object System.IO.StreamReader($pipe, $utf8)
        $writer = New-Object System.IO.StreamWriter($pipe, $utf8)
        $writer.NewLine = "`n"
        $writer.AutoFlush = $true
        $writer.WriteLine($Secret)
        $first = $reader.ReadLine()
        if ($first -and $first -match '"ok":true') { return [pscustomobject]@{ Pipe = $pipe; Reader = $reader; Writer = $writer } }
        $pipe.Dispose()
        return $null
    }
    return $null
}

function Invoke-Channel($Channel, [string]$Line) {
    $Channel.Writer.WriteLine($Line)
    $answer = $Channel.Reader.ReadLine()
    if (-not $answer) { return $null }
    return ($answer | ConvertFrom-Json)
}

# What stands over the window now: a notice (its title and text), a question of the control area, or nothing.
function Get-Form($Channel) {
    $state = Invoke-Channel $Channel 'state'
    if ($null -eq $state) { return $null }
    if ($state.notice) { return [pscustomobject]@{ Over = [string]$state.over; Title = [string]$state.notice; Text = [string]$state.noticeText; Notice = $true } }
    if ($state.over -eq 'choice') { return [pscustomobject]@{ Over = 'choice'; Title = ''; Text = ''; Notice = $false } }
    return [pscustomobject]@{ Over = [string]$state.over; Title = ''; Text = ''; Notice = $false; None = $true }
}

# A notice's controls in Tab order from the focus, until the focus comes back to where it started: each name and role.
function Get-NoticeControls($Channel) {
    $controls = New-Object System.Collections.Generic.List[object]
    $first = Invoke-Channel $Channel 'focus'
    if ($null -eq $first -or -not $first.name) { return $controls }
    $controls.Add([pscustomobject]@{ Name = [string]$first.name; Role = [string]$first.role })
    for ($step = 0; $step -lt 12; $step++) {
        Invoke-Channel $Channel 'keys tab' | Out-Null
        $now = Invoke-Channel $Channel 'focus'
        if ($null -eq $now -or ([string]$now.name -eq $controls[0].Name -and [string]$now.role -eq $controls[0].Role)) { break }
        # A button's accessible name can be unset, Windows reading its text: the value the channel gives then.
        $label = if ([string]$now.name) { [string]$now.name } else { [string]$now.value }
        $controls.Add([pscustomobject]@{ Name = $label; Role = [string]$now.role })
    }
    return $controls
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
    # A build of each checkout's own, so that a worktree's run never takes another checkout's program.
    $buildFolder = Join-Path $work ('build-' + (Split-Path -Leaf $root))
    $program = Join-Path $buildFolder 'AxKit.exe'
    $sourceFiles = @(Get-ChildItem (Join-Path $root 'src') -Recurse -File -Include *.cs, *.csproj, *.json, *.resx | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
    $newest = ($sourceFiles | Measure-Object -Property LastWriteTimeUtc -Maximum).Maximum
    if (-not (Test-Path -LiteralPath $program) -or (Get-Item -LiteralPath $program).LastWriteTimeUtc -lt $newest) {
        "Building AxKit ($(Get-BuildKind 'play')) into $buildFolder ..." | & (Join-Path $PSScriptRoot 'redact.ps1')
        & dotnet build (Join-Path $root 'src\AxKit') -c (Get-BuildKind 'play') -o $buildFolder --nologo -v q 2>&1 | Where-Object { $_ -match ' error ' } | ForEach-Object { "$_" } | & (Join-Path $PSScriptRoot 'redact.ps1')
        $built = $LASTEXITCODE
        & dotnet build-server shutdown | Out-Null
        if ($built -ne 0 -or -not (Test-Path -LiteralPath $program)) { Write-Host 'AxKit did not build.'; exit 2 }
    }
}

# Each app's profile, emptied once at the start of the run: the second pass reads what the first left.
foreach ($one in $chosen) {
    $profileFolder = Join-Path $work $one.Verb
    if (Test-Path -LiteralPath $profileFolder) { Remove-Item -LiteralPath $profileFolder -Recurse -Force }
    New-Item -ItemType Directory -Force -Path (Join-Path $profileFolder 'chat') | Out-Null
}

$secret = ([Guid]::NewGuid().ToString('N') + [Guid]::NewGuid().ToString('N'))
$inherited = @{}
foreach ($entry in Get-ChildItem env:) {
    if ($entry.Name -notlike 'AXKIT_*') { $inherited[$entry.Name] = $entry.Value }
}

$rows = New-Object System.Collections.Generic.List[object]
$problems = New-Object System.Collections.Generic.List[string]
$desktop = [AxKitTools.FirstStartDesktop]::Open()
if ($desktop -eq [IntPtr]::Zero) { Write-Host 'No desktop of its own could be made: nothing is started on this one.'; exit 2 }
try {
    for ($pass = 1; $pass -le $Passes; $pass++) {
        foreach ($one in $chosen) {
            $profileFolder = Join-Path $work $one.Verb
            $variables = @{} + $inherited
            $variables['AXKIT_AUTOMATION'] = $secret
            $variables['AXKIT_HOME'] = $profileFolder
            $variables['AXKIT_NO_REAL_CLAUDE'] = $profileFolder
            [string[]]$names = @($variables.Keys)
            [Array]::Sort($names, [StringComparer]::OrdinalIgnoreCase)
            $block = (($names | ForEach-Object { "$_=$($variables[$_])" }) -join [char]0) + [char]0 + [char]0
            $line = '"' + $program + '" ' + $one.Verb
            if ($one.Verb -eq 'chatcloud') { $line += ' "' + (Join-Path $profileFolder 'chat') + '"' }
            $handle = [IntPtr]::Zero
            $id = [AxKitTools.FirstStartDesktop]::Start($line, (Split-Path $program -Parent), $block, [ref]$handle)
            if ($id -eq 0) { $problems.Add("$($one.Name), pass $($pass): did not start."); continue }
            $channel = $null
            try {
                $channel = Open-Channel $id $secret $handle
                if ($channel -is [string]) { $channel = $null; $problems.Add("$($one.Name), pass $($pass): its pipe is not this user's or is below Medium integrity: refused, nothing written to it."); continue }
                if ($null -eq $channel) { $problems.Add("$($one.Name), pass $($pass): its channel did not answer within $Limit s (a hidden start, a folder picker or an end)."); continue }
                # A window of a test run is shown without activation and has no focus to read: activated on the run's
                # own desktop (the channel's activate, which never reaches the user's desktop), as a script's start does.
                Invoke-Channel $channel 'activate' | Out-Null
                $order = 0
                $lastSeen = ''
                $sameTimes = 0
                $quietSince = Get-Date
                $until = (Get-Date).AddSeconds($Limit * 4)
                while ((Get-Date) -lt $until) {
                    $form = Get-Form $channel
                    if ($null -eq $form) { $problems.Add("$($one.Name), pass $($pass): the window ended while it was read."); break }
                    if ($form.PSObject.Properties['None']) {
                        if (((Get-Date) - $quietSince).TotalSeconds -ge $Quiet) { break }
                        Start-Sleep -Milliseconds 400
                        continue
                    }
                    # The hold of a form that came by itself: its keys wait a moment after it shows (AX-6.4).
                    Start-Sleep -Milliseconds 1500
                    $answers = @()
                    $startsOn = -1
                    $controls = $null
                    if ($form.Notice) {
                        $controls = Get-NoticeControls $channel
                        $answers = @($controls | Where-Object { $_.Role -eq 'PushButton' } | ForEach-Object { $_.Name })
                        if ($controls.Count -gt 0 -and $controls[0].Role -eq 'PushButton') { $startsOn = 0 }
                    } else {
                        $list = Invoke-Channel $channel 'list'
                        if ($list -and -not $list.error) {
                            $form.Title = [string]$list.name
                            $answers = @($list.items | ForEach-Object { [string]$_ })
                            $startsOn = [int]$list.selected
                        }
                    }
                    $order++
                    $focusFirst = if ($form.Notice -and $controls -and $controls.Count -gt 0) { "$($controls[0].Name) ($($controls[0].Role))" } else { '' }
                    $row = ConvertTo-FirstStartRow $one.Name $pass $order $form.Over $form.Title $form.Text $answers $startsOn $focusFirst
                    $rows.Add($row)
                    $seen = $form.Title + '|' + $form.Text
                    if ($seen -eq $lastSeen) { $sameTimes++ } else { $sameTimes = 0 }
                    $lastSeen = $seen
                    $decline = Select-FirstStartDecline $answers
                    if ($decline -lt 0 -or $sameTimes -ge 2) {
                        $why = if ($decline -lt 0) { 'no answer agrees to nothing' } else { 'the same form came back after its answer' }
                        $problems.Add("$($one.Name), pass $($pass): reading stopped at ""$($row.title)"": $why.")
                        break
                    }
                    if ($form.Notice) {
                        # The focus is back on the first control after the round of Tab: Tab on to the declining button.
                        $target = $answers[$decline]
                        $steps = 0
                        for ($i = 0; $i -lt $controls.Count; $i++) { if ($controls[$i].Name -eq $target -and $controls[$i].Role -eq 'PushButton') { $steps = $i; break } }
                        for ($i = 0; $i -lt $steps; $i++) { Invoke-Channel $channel 'keys tab' | Out-Null }
                        $focused = Invoke-Channel $channel 'focus'
                        $focusedLabel = if ([string]$focused.name) { [string]$focused.name } else { [string]$focused.value }
                        if ($focusedLabel -ne $target) { $problems.Add("$($one.Name), pass $($pass): the focus did not reach ""$target"": reading stopped."); break }
                        Invoke-Channel $channel 'keys enter' | Out-Null
                    } else {
                        $moves = $decline - $startsOn
                        $key = if ($moves -ge 0) { 'down' } else { 'up' }
                        for ($i = 0; $i -lt [Math]::Abs($moves); $i++) { Invoke-Channel $channel "keys $key" | Out-Null }
                        $now = Invoke-Channel $channel 'list'
                        if ([int]$now.selected -ne $decline) { $problems.Add("$($one.Name), pass $($pass): the list did not reach ""$($answers[$decline])"": reading stopped."); break }
                        # A list that came by itself answers at once on Shift+Enter, through the same gate as a second Enter.
                        Invoke-Channel $channel 'keys shift+enter' | Out-Null
                    }
                    Start-Sleep -Milliseconds 800
                    $quietSince = Get-Date
                }
            } catch {
                $problems.Add("$($one.Name), pass $($pass): $($_.Exception.Message)")
            } finally {
                if ($channel) { $channel.Pipe.Dispose() }
                $children = @(Get-CimInstance Win32_Process -Filter "ParentProcessId = $id" | ForEach-Object { [int]$_.ProcessId })
                [AxKitTools.FirstStartDesktop]::AskToClose($desktop, $id) | Out-Null
                if (-not [AxKitTools.FirstStartDesktop]::Ended($handle, 3000)) {
                    & taskkill.exe /T /F /PID $id 2>&1 | Out-Null
                    [AxKitTools.FirstStartDesktop]::Ended($handle, 3000) | Out-Null
                }
                foreach ($child in $children) {
                    if (Get-Process -Id $child -ErrorAction SilentlyContinue) { & taskkill.exe /T /F /PID $child 2>&1 | Out-Null }
                }
                [AxKitTools.FirstStartDesktop]::Release($handle)
            }
        }
    }
} finally {
    [AxKitTools.FirstStartDesktop]::Close($desktop)
}

# The page.
foreach ($row in $rows) {
    Write-Host ''
    Write-Host "$($row.app), pass $($row.pass), form $($row.order): $($row.kind) ($($row.over)): $($row.title)"
    if ($row.text) { Write-Host "  Text: $($row.text -replace '\s+', ' ')" }
    Write-Host "  Answers: $($row.answers -join ' | '); the focus starts on: $($row.focusAt); answered: $($row.answered)"
}
Write-Host ''
$kinds = @('consent', 'reminder', 'question', 'update', 'error')
for ($pass = 1; $pass -le $Passes; $pass++) {
    Write-Host "Pass $($pass): app, forms, then by kind ($($kinds -join ', '))"
    foreach ($one in $chosen) {
        $mine = @($rows | Where-Object { $_.app -eq $one.Name -and $_.pass -eq $pass })
        $cells = $kinds | ForEach-Object { $kind = $_; @($mine | Where-Object { $_.kind -eq $kind }).Count }
        Write-Host ('  {0,-13} {1,3}   {2}' -f $one.Name, $mine.Count, ($cells -join ' '))
    }
    $total = @($rows | Where-Object { $_.pass -eq $pass })
    Write-Host ('  {0,-13} {1,3}' -f 'all', $total.Count)
}
$onYes = @($rows | Where-Object { $_.startsYes })
Write-Host ''
Write-Host "Forms that start on an answer that agrees: $($onYes.Count)"
foreach ($row in $onYes) { Write-Host "  $($row.app), pass $($row.pass): $($row.title) (starts on $($row.startsOn))" }
foreach ($problem in $problems) { Write-Host "Not read: $problem" }

$file = Join-Path $env:TEMP ('axkit-work\first-start-' + (Get-Date -Format 'yyyyMMdd-HHmm') + '.json')
# Plain arrays: Windows PowerShell 5.1 does not take a generic list inside a hashtable here ("Argument types do not match").
$written = New-Object PSObject -Property ([ordered]@{ rows = [object[]]$rows.ToArray(); problems = [string[]]$problems.ToArray() })
$json = ConvertTo-Json -InputObject $written -Depth 5
[IO.File]::WriteAllText($file, $json, (New-Object System.Text.UTF8Encoding($false)))
"The rows: $file" | & (Join-Path $PSScriptRoot 'redact.ps1')
if ($problems | Where-Object { $_ -match 'did not start|did not answer|refused' }) { exit 1 }
exit 0
