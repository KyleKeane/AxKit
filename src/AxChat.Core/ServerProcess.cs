using System.ComponentModel;
using System.Diagnostics;
using AxKit.Core;

namespace AxChat.Core;

/// <summary>
/// The llama.cpp server axChat started (SPEC.md CH-10.1, CH-10.2, CH-10.6): <c>llama-server.exe</c> as a child with
/// <see cref="LlamaServer.Arguments"/> and <see cref="LlamaServer.Environment"/> and nothing else, its working folder
/// the program's own (never the model folder, from which ggml would load a library, the second look at C2, H1), in a
/// Windows job of its own (<see cref="ChildJob"/>, a start without one refused), so that it and the model processes the
/// router starts end with axChat however axChat ends; <see cref="Stop"/> ends them all at once; <see cref="Ended"/>
/// says when it ended, and <see cref="StopAsked"/> whether <see cref="Stop"/> ended it; its <see cref="Watchdog"/>
/// watches it from its start. Its output is not read: no console window, nothing of what it prints kept
/// (local-system.md D1). Also the reading of a build's <c>--help</c> before each start (<see cref="HelpAsync"/>). The
/// key is a new one for each start, in the environment and in axChat's memory alone, never on disk (H2, H3).
/// </summary>
public sealed class ServerProcess : IDisposable
{
    /// <summary>How long a build's help may take.</summary>
    public static readonly TimeSpan HelpTime = TimeSpan.FromSeconds(15);

    /// <summary>The words of a start refused because Windows gave no job to hold the server's processes.</summary>
    public const string NoJobWords = "Windows gave no job to hold the server and its model processes, so it was not started";

    private readonly Process _process;
    private readonly ChildJob _job;
    private volatile bool _stopping;

    private ServerProcess(Process process, ChildJob job, LaunchPlan plan)
    {
        _process = process;
        _job = job;
        Program = plan.Program;
        Port = plan.Port;
    }

    /// <summary>The program started, as the user chose it and approved it (SPEC.md CH-10.6).</summary>
    public string Program { get; }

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

    /// <summary>The ids of the processes of the server's job now: the router, its model processes, the console host Windows gave it; empty once they have ended.</summary>
    public IReadOnlyList<int> ProcessIds() => _job.ProcessIds();

    /// <summary>The program's <c>--help</c>, with the start's environment, under <see cref="HelpTime"/>: what it printed, or null when it did not end in time or could not be started.</summary>
    public static async Task<string?> HelpAsync(string program, IReadOnlyDictionary<string, string> environment, CancellationToken stop)
    {
        var start = StartInfo(program, ["--help"], environment);
        try
        {
            // Outside call, program, llama-server: the user's llama-server.exe with --help alone, before each start, so that a
            // start with an option the build does not know is refused with the reason (CH-10.2); it starts no server.
            var result = await ProcessRun.RunAsync(start, [], HelpTime, stop).ConfigureAwait(false);
            return result.Stopped ? null : result.Output + result.Error;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            return null;
        }
    }

    /// <summary>
    /// The server started with exactly the plan's arguments and the environment given, in a job, and watched from that
    /// moment (<see cref="Watchdog"/>), which stops it at a violation and hands the violation to
    /// <paramref name="violated"/> on its own thread. Throws <see cref="Win32Exception"/> when Windows cannot start it,
    /// and <see cref="InvalidOperationException"/> with <see cref="NoJobWords"/> when Windows gives no job for it (a
    /// server that was started is stopped first).
    /// </summary>
    public static ServerProcess Launch(LaunchPlan plan, IReadOnlyDictionary<string, string> environment, Action<WatchViolation> violated)
    {
        var job = ChildJob.TryCreate() ?? throw new InvalidOperationException(NoJobWords);
        var start = StartInfo(plan.Program, LlamaServer.Arguments(plan), environment);
        // Outside call, program, llama-server: the user's llama-server.exe started by Session, Start the server, as the router
        // of the model folder on 127.0.0.1 alone with the options of local-system.md section 4 and nothing else, its key and
        // the allowed names alone in its environment, in a job that ends it and its model processes with axChat (CH-10).
        var process = new Process { StartInfo = start };
        try
        {
            process.Start();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            job.Dispose();
            process.Dispose();
            throw;
        }

        if (!job.Add(process))
        {
            Kill(process);
            process.Dispose();
            job.Dispose();
            throw new InvalidOperationException(NoJobWords);
        }

        var running = new ServerProcess(process, job, plan);
        // A task, not an event: an end that comes before anyone listens is still seen.
        running.Ended = WaitAsync(process);
        running.Watchdog = new Watchdog(running, violated);
        return running;
    }

    /// <summary>Ends the server and every model process it started, at once, and its watchdog; nothing when it has ended.</summary>
    public void Stop()
    {
        _stopping = true;
        Watchdog?.Dispose();
        _job.Terminate();
        Kill(_process);
    }

    public void Dispose()
    {
        Stop();
        _job.Dispose();
        _process.Dispose();
    }

    /// <summary>
    /// A start of the program with these arguments, one by one, and this environment alone: no window, no shell, no
    /// output kept, the working folder the program's own (the second look at C2, H1: ggml loads its backends from the
    /// working folder, and the model folder is anyone's to fill).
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
}
