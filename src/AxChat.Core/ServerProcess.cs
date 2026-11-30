using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using AxKit.Core;

namespace AxChat.Core;

/// <summary>
/// The llama.cpp server axChat started (SPEC.md CH-10.1, CH-10.2, CH-10.6): <c>llama-server.exe</c> as a child with
/// <see cref="LlamaServer.Arguments"/> and <see cref="LlamaServer.Environment"/> and nothing else, its working folder
/// the program's own (never the model folder, from which ggml would load a library, the second look at C2, H1). The
/// program started is the file the user approved (the second look at C3, H1): started suspended from the path Windows
/// gives for the held, hashed file, its image checked to be that very file by its identity (<see cref="ProgramFile"/>),
/// put into a Windows job of its own (<see cref="ChildJob"/>, a start without one refused) and only then let run
/// (<see cref="StartApproved"/>), so that nothing of another program runs and the server is in its job from its first
/// instruction; the approved file stays open for the server's whole life, so that it is neither renamed nor replaced
/// while it runs (H2). It and the model processes the router starts end with axChat however axChat ends;
/// <see cref="Stop"/> ends them all at once; <see cref="Ended"/> says when it ended, and <see cref="StopAsked"/> whether
/// <see cref="Stop"/> ended it; its <see cref="Watchdog"/> watches it from its start. Its output is not read: no console
/// window, nothing of what it prints kept (local-system.md D1). Also the reading of a build's <c>--help</c> before each
/// start (<see cref="HelpAsync"/>), without the key, in a job of its own, under a time limit. The key is a new one for
/// each start, in the environment and in axChat's memory alone, never on disk (the second look at C2, H2, H3).
/// </summary>
public sealed class ServerProcess : IDisposable
{
    /// <summary>How long a build's help may take.</summary>
    public static readonly TimeSpan HelpTime = TimeSpan.FromSeconds(15);

    /// <summary>The words of a start refused because Windows gave no job to hold the server's processes.</summary>
    public const string NoJobWords = "Windows gave no job to hold the server and its model processes, so it was not started";

    /// <summary>The words of a start refused because the program Windows was about to run was not the file approved (the second look at C3, H1).</summary>
    public const string NotTheApprovedWords = "The program Windows started was not the file you approved, so it was ended before it ran";

    /// <summary>The words of a start refused because Windows did not say which file the program is.</summary>
    public const string NoIdentityWords = "Windows did not say which file the server program is, so axChat cannot check that the program it starts is the one you approved";

    private readonly Process _process;
    private readonly ChildJob _job;
    private readonly FileStream _held;
    private volatile bool _stopping;

    private ServerProcess(Process process, ChildJob job, FileStream held, LaunchPlan plan, FileIdentity approved)
    {
        _process = process;
        _job = job;
        _held = held;
        Program = plan.Program;
        Port = plan.Port;
        Approved = approved;
    }

    /// <summary>The program started, as the user chose it and approved it (SPEC.md CH-10.6).</summary>
    public string Program { get; }

    /// <summary>The identity of the approved file, held open while the server runs: every process of its job runs this file, or Windows' console host (<see cref="ServerWatch.CheckPrograms"/>).</summary>
    public FileIdentity Approved { get; }

    /// <summary>The port it was given, on 127.0.0.1.</summary>
    public int Port { get; }

    /// <summary>The watchdog of this server (SPEC.md CH-10.6), from its start to its end.</summary>
    public Watchdog? Watchdog { get; private set; }

    /// <summary>Done when the server has ended, with its exit code (-1 when Windows gave none); <see cref="StopAsked"/> says whether <see cref="Stop"/> ended it.</summary>
    public Task<int> Ended { get; private set; } = Task.FromResult(-1);

    /// <summary>Whether <see cref="Stop"/> was asked: an end that follows is the user's, not the server's own.</summary>
    public bool StopAsked => _stopping;

    /// <summary>The process's id.</summary>
    public int Id => _process.Id;

    /// <summary>Whether the process has ended.</summary>
    public bool HasExited
    {
        get
        {
            try
            {
                return _process.HasExited;
            }
            catch (InvalidOperationException)
            {
                return true;
            }
        }
    }

    /// <summary>The ids of the processes of the server's job now: the router, its model processes, the console host Windows gave it; empty once the job is closed; null when Windows gave no list (<see cref="ChildJob.ProcessIds"/>).</summary>
    public IReadOnlyList<int>? ProcessIds() => _job.ProcessIds();

    /// <summary>
    /// The program's <c>--help</c>, started from the path Windows gives for the held, approved file, with
    /// <paramref name="environment"/> (the start's without its key, the second look at C3, L1), in a job of its own
    /// that ends whatever it started, under <see cref="HelpTime"/>: what it printed, or the reason there is nothing to
    /// read (it did not end in time, could not be started, was not the approved file).
    /// </summary>
    public static async Task<(string? Help, string? Problem)> HelpAsync(FileStream held, IReadOnlyDictionary<string, string> environment, CancellationToken stop)
    {
        if (ProgramFile.IdentityOf(held.SafeFileHandle) is not { } approved || StartPathOf(held) is not { } path)
        {
            return (null, NoIdentityWords);
        }

        using var job = ChildJob.TryCreate();
        if (job is null)
        {
            return (null, NoJobWords);
        }

        var notApproved = false;
        var start = StartInfo(path, ["--help"], environment);
        try
        {
            // Outside call, program, llama-server: the user's llama-server.exe with --help alone, before each start, so that a
            // start with an option the build does not know is refused with the reason (CH-10.2); it starts no server, gets
            // no key, and runs in a job of its own, its image checked to be the approved file at once (C3b, L1).
            var result = await ProcessRun.RunAsync(start, [], HelpTime, stop, process =>
            {
                if (!job.Add(process) || ProgramFile.ImageOf(process.Handle) != approved)
                {
                    notApproved = true;
                    Kill(process);
                }
            }).ConfigureAwait(false);
            return notApproved ? (null, NotTheApprovedWords)
                : result.Stopped ? (null, $"The server program did not answer its --help within {HelpTime.TotalSeconds:0} seconds, so axChat cannot check its options")
                : (result.Output + result.Error, null);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            return (null, "Windows did not start the server program for its --help, so axChat cannot check its options");
        }
    }

    /// <summary>
    /// The server started from the held, approved file <paramref name="held"/> with exactly the plan's arguments and
    /// the environment given (<see cref="StartApproved"/>), in a job, and watched from that moment
    /// (<see cref="Watchdog"/>), which stops it at a violation and hands the violation to <paramref name="violated"/>
    /// on its own thread. The server keeps <paramref name="held"/> open until it is disposed. Throws
    /// <see cref="Win32Exception"/> when Windows cannot start it, and <see cref="InvalidOperationException"/> with
    /// <see cref="NoJobWords"/>, <see cref="NotTheApprovedWords"/> or <see cref="NoIdentityWords"/> (nothing of the
    /// program has run then); the caller still owns <paramref name="held"/> after a throw.
    /// </summary>
    public static ServerProcess Launch(LaunchPlan plan, FileStream held, IReadOnlyDictionary<string, string> environment, Action<WatchViolation> violated)
    {
        if (ProgramFile.IdentityOf(held.SafeFileHandle) is not { } approved || StartPathOf(held) is not { } path)
        {
            throw new InvalidOperationException(NoIdentityWords);
        }

        var job = ChildJob.TryCreate() ?? throw new InvalidOperationException(NoJobWords);
        Process process;
        try
        {
            process = StartApproved(path, approved, LlamaServer.Arguments(plan), environment, job);
        }
        catch
        {
            job.Dispose();
            throw;
        }

        var running = new ServerProcess(process, job, held, plan, approved);
        // A task, not an event: an end that comes before anyone listens is still seen.
        running.Ended = WaitAsync(process);
        running.Watchdog = new Watchdog(running, violated);
        return running;
    }

    /// <summary>
    /// The program at <paramref name="path"/> started suspended (no window, no handle of axChat's inherited, the
    /// arguments one by one, this environment alone, its own folder its working folder); the file its process is about
    /// to run checked to be <paramref name="approved"/>, else it is ended before it ran; put into
    /// <paramref name="job"/>, else ended; then let run. Throws <see cref="Win32Exception"/> when Windows cannot start
    /// it, and <see cref="InvalidOperationException"/> with <see cref="NotTheApprovedWords"/> or <see cref="NoJobWords"/>.
    /// </summary>
    public static Process StartApproved(string path, FileIdentity approved, IReadOnlyList<string> arguments, IReadOnlyDictionary<string, string> environment, ChildJob job)
    {
        var commandLine = new StringBuilder(SystemPrograms.QuoteArgument(path));
        foreach (var argument in arguments)
        {
            commandLine.Append(' ').Append(SystemPrograms.QuoteArgument(argument));
        }

        var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>() };
        // Outside call, program, llama-server: the user's llama-server.exe started by Session, Start the server, as the router
        // of the model folder on 127.0.0.1 alone with the options of local-system.md section 4 and nothing else, its key and
        // the allowed names alone in its environment; suspended until it is checked to be the approved file and is in the
        // job that ends it and its model processes with axChat (CH-10, CH-10.6).
        if (!CreateProcessW(path, commandLine, 0, 0, false, CreateSuspended | CreateNoWindow | CreateUnicodeEnvironment, EnvironmentBlock(environment),
                Path.GetDirectoryName(path), ref startup, out var started))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        try
        {
            if (ProgramFile.ImageOf(started.Process) != approved)
            {
                throw new InvalidOperationException(NotTheApprovedWords);
            }

            var process = Process.GetProcessById(started.ProcessId);
            // Opened now, while the suspended process holds its id: the wait for its end and its exit code are this one's.
            _ = process.SafeHandle;
            if (!job.Add(process))
            {
                process.Dispose();
                throw new InvalidOperationException(NoJobWords);
            }

            if (ResumeThread(started.Thread) == uint.MaxValue)
            {
                process.Dispose();
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }

            return process;
        }
        catch
        {
            TerminateProcess(started.Process, 1);
            throw;
        }
        finally
        {
            CloseHandle(started.Thread);
            CloseHandle(started.Process);
        }
    }

    /// <summary>The environment as Windows takes it at a start: each <c>name=value</c> ended by a null, sorted by name in any case, and one more null at the end.</summary>
    public static char[] EnvironmentBlock(IReadOnlyDictionary<string, string> environment)
    {
        var block = new StringBuilder();
        foreach (var (name, value) in environment.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
        {
            block.Append(name).Append('=').Append(value).Append('\0');
        }

        return block.Append('\0').ToString().ToCharArray();
    }

    /// <summary>The path Windows gives for the held file, as a program is started from (<see cref="ProgramFile.StartPath"/>); null when it gives none.</summary>
    public static string? StartPathOf(FileStream held) =>
        ProgramFile.FinalPath(held.SafeFileHandle) is { } final ? ProgramFile.StartPath(final) : null;

    /// <summary>Ends the server and every model process it started, at once, and its watchdog; nothing when it has ended.</summary>
    public void Stop()
    {
        _stopping = true;
        Watchdog?.Dispose();
        _job.Terminate();
        Kill(_process);
    }

    /// <summary>Ends the server, closes its job and lets the approved file go.</summary>
    public void Dispose()
    {
        Stop();
        _job.Dispose();
        _process.Dispose();
        _held.Dispose();
    }

    /// <summary>
    /// A start of the program with these arguments, one by one, and this environment alone: no window, no shell, no
    /// output kept, the working folder the program's own (the second look at C2, H1: ggml loads its backends from the
    /// working folder, and the model folder is anyone's to fill). The help's run (<see cref="HelpAsync"/>).
    /// </summary>
    public static ProcessStartInfo StartInfo(string program, IReadOnlyList<string> arguments, IReadOnlyDictionary<string, string> environment)
    {
        var start = new ProcessStartInfo(program)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(program)) ?? string.Empty,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment.Clear();
        foreach (var (name, value) in environment)
        {
            start.Environment[name] = value;
        }

        return start;
    }

    private static void Kill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or AggregateException)
        {
            // Gone already; the job has ended what was left.
        }
    }

    private static async Task<int> WaitAsync(Process process)
    {
        try
        {
            await process.WaitForExitAsync().ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
            return -1;
        }

        return ExitCode(process);
    }

    private static int ExitCode(Process process)
    {
        try
        {
            return process.ExitCode;
        }
        catch (InvalidOperationException)
        {
            return -1;
        }
    }

    private const uint CreateSuspended = 0x4;
    private const uint CreateNoWindow = 0x08000000;
    private const uint CreateUnicodeEnvironment = 0x400;

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfo
    {
        public int Size;
        public nint Reserved;
        public nint Desktop;
        public nint Title;
        public int X;
        public int Y;
        public int XSize;
        public int YSize;
        public int XCountChars;
        public int YCountChars;
        public int FillAttribute;
        public int Flags;
        public short ShowWindow;
        public short Reserved2Size;
        public nint Reserved2;
        public nint StandardInput;
        public nint StandardOutput;
        public nint StandardError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation
    {
        public nint Process;
        public nint Thread;
        public int ProcessId;
        public int ThreadId;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateProcessW(string application, StringBuilder commandLine, nint processAttributes, nint threadAttributes, bool inheritHandles,
        uint flags, char[] environment, string? directory, ref StartupInfo startup, out ProcessInformation information);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint ResumeThread(nint thread);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateProcess(nint process, uint exitCode);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);
}
