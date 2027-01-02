using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using AxKit.Core;

namespace AxChatLocal.Core;

/// <summary>
/// The llama.cpp server axChatLocal started (SPEC.md CH-10.1, CH-10.2): <c>llama-server.exe</c> as a child process with
/// <see cref="LlamaServer.Arguments"/> and <see cref="LlamaServer.Environment"/> and nothing else, the arguments handed
/// over one by one, no window, its output unread, its working folder the program's own (never the model folder, from
/// which ggml would load a library). It is put into a Windows job (<see cref="ChildJob"/>), so that it and the model
/// processes the router starts end with axChatLocal however axChatLocal ends; a start without a job is refused.
/// <see cref="Stop"/> ends them all at once; <see cref="Ended"/> says when it ended, and <see cref="StopAsked"/>
/// whether <see cref="Stop"/> ended it. Also the reading of a build's <c>--help</c> before each start
/// (<see cref="HelpAsync"/>): the same start with its output read, without the key, under a time limit, run by
/// <see cref="ProcessRun"/>. The key is a
/// new one for each start, in the environment and in axChatLocal's memory alone, never on disk.
/// </summary>
public sealed class ServerProcess : IDisposable
{
    /// <summary>How long a build's help may take.</summary>
    public static readonly TimeSpan HelpTime = TimeSpan.FromSeconds(15);

    /// <summary>The words of a start refused because Windows gave no job to hold the server's processes.</summary>
    public const string NoJobWords = "Windows gave no job to hold the server and its model processes, so it was not started";

    /// <summary>The words of the help's start that Windows refused.</summary>
    public const string HelpNotStartedWords = "Windows did not start the server program for its --help, so axChatLocal cannot check its options";

    /// <summary>The words of a server stopped because its port does not listen on this computer alone (<see cref="ListensHereAlone"/>).</summary>
    public const string NotHereAloneWords = "llama.cpp's server was stopped: its port does not listen on this computer alone (127.0.0.1)";

    /// <summary>The words of a server stopped because Windows did not say where its port listens (<see cref="ListenersNow"/> gave nothing).</summary>
    public const string HereAloneNotKnownWords = "llama.cpp's server was stopped: Windows did not let axChatLocal read whether its port listens on this computer alone";

    /// <summary><c>STATUS_DLL_NOT_FOUND</c>: the exit code of a program whose library Windows' loader did not find.</summary>
    public const int LibraryNotFoundCode = unchecked((int)0xC0000135);

    /// <summary>The words of an end with <see cref="LibraryNotFoundCode"/>: no window of Windows' own says it (the start is made with critical errors failed, not shown).</summary>
    public const string LibraryNotFoundWords = "A library the server program needs was not found: a library it loads must be in its own folder or in Windows' own folders";

    /// <summary>The words of an end by itself with its exit code: <see cref="LibraryNotFoundWords"/> for a library not found, else the code.</summary>
    public static string EndWords(int code) =>
        code == LibraryNotFoundCode ? LibraryNotFoundWords : $"code {code}";

    /// <summary>The most of each of a help's outputs kept, in characters; the rest is read and dropped (b12810's is 64 KB).</summary>
    private const int MostHelp = 4 * 1024 * 1024;

    /// <summary>
    /// Held across a start's read, change and restore of this process's error mode (<see cref="SetErrorMode"/>, which
    /// is the whole process's), the start itself between: two starts at once can neither leave the mode changed nor
    /// start a program without it. Never held across a wait.
    /// </summary>
    private static readonly object ErrorModeGate = new();

    private readonly Process _process;
    private readonly ChildJob _job;
    private volatile bool _stopping;

    private ServerProcess(Process process, ChildJob job, int port)
    {
        _process = process;
        _job = job;
        Port = port;
    }

    /// <summary>The port it was given, on 127.0.0.1.</summary>
    public int Port { get; }

    /// <summary>Done when the server has ended, with its exit code (-1 when Windows gave none); <see cref="StopAsked"/> says whether <see cref="Stop"/> ended it.</summary>
    public Task<int> Ended { get; private set; } = Task.FromResult(-1);

    /// <summary>Whether <see cref="Stop"/> was asked: an end that follows is the user's, not the server's own.</summary>
    public bool StopAsked => _stopping;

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

    /// <summary>
    /// How a program of the server's is started, for the server and for its help alike: the arguments one by one (never
    /// one command line), <paramref name="environment"/> alone, the program's own folder as the working folder, no
    /// window, no shell; its output read, as UTF-8, only when <paramref name="readOutput"/> (the help). Pure.
    /// </summary>
    public static ProcessStartInfo StartInfo(string program, IReadOnlyList<string> arguments, IReadOnlyDictionary<string, string> environment, bool readOutput)
    {
        var start = new ProcessStartInfo(program)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(program) ?? string.Empty,
            RedirectStandardOutput = readOutput,
            RedirectStandardError = readOutput,
            StandardOutputEncoding = readOutput ? Encoding.UTF8 : null,
            StandardErrorEncoding = readOutput ? Encoding.UTF8 : null,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        // Security rule SR-132: The model's server is started with a closed list of options.
        start.Environment.Clear();
        foreach (var (name, value) in environment)
        {
            start.Environment[name] = value;
        }

        return start;
    }

    /// <summary>
    /// The program's <c>--help</c>, started as the server is (<see cref="StartInfo"/>) with its output read, with
    /// <paramref name="environment"/> (the start's without its key), in a job of its own, under <see cref="HelpTime"/>:
    /// what it printed, its output and then its error output, or the reason there is nothing to read in words true of
    /// the help (<see cref="ChildJob.RefusedWords"/> where Windows would not put it into its job). The run is <see cref="ProcessRun"/>'s, whose reads wait on threads of their own, so that what the
    /// program printed is read however busy the thread pool is. Of each output the first <see cref="MostHelp"/>
    /// characters are kept and the rest dropped; the help is read from what was kept.
    /// </summary>
    public static async Task<(string? Help, string? Problem)> HelpAsync(string program, IReadOnlyDictionary<string, string> environment, CancellationToken stop)
    {
        using var job = ChildJob.TryCreate();
        if (job is null)
        {
            return (null, "Windows gave no job to hold the server program's --help, so axChatLocal cannot check its options");
        }

        // Critical errors failed for the start alone, as in Start: RunAsync starts the program on this thread before it
        // hands back its task (its summary promises it), so the mode is as it was right after, and the gate is let go
        // before anything is awaited.
        Task<ProcessResult> run;
        lock (ErrorModeGate)
        {
            var mode = GetErrorMode();
            SetErrorMode(mode | FailCriticalErrors);
            try
            {
                // Outside call, program, llama-server: the user's llama-server.exe with --help alone before each start of
                // the server, without the key, in a job of its own, its output read, so that a start with an option the
                // build does not know is refused with the reason (CH-10, CH-10.2).
                run = ProcessRun.RunAsync(StartInfo(program, ["--help"], environment, readOutput: true), [], HelpTime, stop, process => job.AddOrEnd(process), MostHelp);
            }
            finally
            {
                SetErrorMode(mode);
            }
        }

        ProcessResult result;
        try
        {
            result = await run.ConfigureAwait(false);
        }
        catch (InvalidOperationException ex) when (ex.Message == ChildJob.RefusedWords)
        {
            // Started, and ended at once: Windows would not put it into its job (ChildJob.AddOrEnd).
            return (null, ChildJob.RefusedWords);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return (null, HelpNotStartedWords);
        }

        if (result.Stopped)
        {
            return (null, $"The server program did not answer its --help within {HelpTime.TotalSeconds:0} seconds, so axChatLocal cannot check its options");
        }

        if (result.ExitCode == LibraryNotFoundCode)
        {
            return (null, LibraryNotFoundWords);
        }

        return (result.Output + "\n" + result.Error, null);
    }

    /// <summary>
    /// The server started with exactly the plan's arguments and the environment given (<see cref="StartInfo"/>), in a
    /// job that ends it with axChatLocal. Throws <see cref="Win32Exception"/> or <see cref="InvalidOperationException"/>
    /// when Windows cannot start it, the latter with <see cref="NoJobWords"/> when Windows gave no job (nothing is
    /// started then) and with <see cref="ChildJob.RefusedWords"/> when Windows would not put the server into it (the
    /// program is ended then).
    /// </summary>
    public static ServerProcess Launch(LaunchPlan plan, IReadOnlyDictionary<string, string> environment)
    {
        // Security rule SR-132: The model's server is started with a closed list of options.
        var job = ChildJob.TryCreate() ?? throw new InvalidOperationException(NoJobWords);
        Process process;
        try
        {
            process = Start(StartInfo(plan.Program, LlamaServer.Arguments(plan), environment, readOutput: false), job);
        }
        catch
        {
            job.Dispose();
            throw;
        }

        // A task, not an event: an end that comes before anyone listens is still seen.
        return new ServerProcess(process, job, plan.Port) { Ended = WaitAsync(process) };
    }

    /// <summary>
    /// Whether <paramref name="port"/> listens on this computer alone: among Windows' listening TCP endpoints
    /// (<paramref name="listeners"/>) at least one has the port, and every one that has it is a loopback address
    /// (127.0.0.1 or ::1). Pure; the window asks it once the server answered (<see cref="ListenersNow"/>).
    /// </summary>
    public static bool ListensHereAlone(IEnumerable<IPEndPoint> listeners, int port)
    {
        var onPort = listeners.Where(listener => listener.Port == port).ToList();
        // Security rule SR-132: The model's server is started with a closed list of options.
        return onPort.Count > 0 && onPort.All(listener => IPAddress.IsLoopback(listener.Address));
    }

    /// <summary>Windows' listening TCP endpoints now, read from its table (no request is made); null when Windows does not give the table.</summary>
    public static IReadOnlyList<IPEndPoint>? ListenersNow()
    {
        try
        {
            return IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
        }
        catch (NetworkInformationException)
        {
            return null;
        }
    }

    /// <summary>
    /// <see cref="ListensHereAlone"/> for what <see cref="ListenersNow"/> gave: not known (null) when Windows gave no
    /// table. At the start the window stops a server of which it is not known (<see cref="HereAloneNotKnownWords"/>);
    /// on F7 it is said as not known (<see cref="SafetyWords"/>).
    /// </summary>
    public static bool? HereAlone(IReadOnlyList<IPEndPoint>? listeners, int port) =>
        listeners is null ? null : ListensHereAlone(listeners, port);

    /// <summary>What F7, Safety, says of a running server: it listens on this computer alone, it does not, or that is not known (null).</summary>
    public static string SafetyWords(bool? hereAlone) => hereAlone switch
    {
        true => "llama.cpp's server is running and listens on this computer alone, 127.0.0.1",
        false => "llama.cpp's server is running, and its port does not listen on this computer alone: Session, Stop the server stops it",
        null => "llama.cpp's server is running; whether its port listens on this computer alone is not known: Windows did not let axChatLocal read its table of listeners",
    };

    /// <summary>Ends the server and every model process it started, at once; nothing when it has ended.</summary>
    public void Stop()
    {
        _stopping = true;
        _job.Terminate();
        Kill(_process);
    }

    /// <summary>Ends the server and closes its job.</summary>
    public void Dispose()
    {
        Stop();
        _job.Dispose();
        _process.Dispose();
    }

    /// <summary>
    /// The server's start: the program started and put into <paramref name="job"/>; one Windows would not
    /// put into the job is ended, and the start refused with <see cref="ChildJob.RefusedWords"/>
    /// (<see cref="ChildJob.AddOrEnd"/>). Made with critical errors
    /// failed, which the child inherits, so that a library it does not find ends it with its code and shows no window
    /// of Windows' own; this process's mode is as it was right after (<see cref="ErrorModeGate"/>).
    /// </summary>
    private static Process Start(ProcessStartInfo start, ChildJob job)
    {
        // A run through axKit Tools the user was not asked about starts no program (ToolDoor); thrown as a refused start.
        ToolDoor.StartProgram();
        Process process;
        lock (ErrorModeGate)
        {
            var mode = GetErrorMode();
            try
            {
                SetErrorMode(mode | FailCriticalErrors);
                // Outside call, program, llama-server: the user's llama-server.exe, in the job that ends it and its model
                // processes with axChatLocal: by Session, Start the server as the router of the model folder on 127.0.0.1 alone
                // with the options of local-system.md section 4 and nothing else, its key and the allowed names alone in
                // its environment (CH-10); its --help is started in HelpAsync.
                process = Process.Start(start) ?? throw new InvalidOperationException("Windows started no process");
            }
            finally
            {
                SetErrorMode(mode);
            }
        }

        job.AddOrEnd(process);
        return process;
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

    /// <summary><c>SEM_FAILCRITICALERRORS</c>: no window of Windows' own for a critical error, a missing library among them.</summary>
    private const uint FailCriticalErrors = 0x1;

    [DllImport("kernel32.dll")]
    private static extern uint GetErrorMode();

    [DllImport("kernel32.dll")]
    private static extern uint SetErrorMode(uint mode);
}
