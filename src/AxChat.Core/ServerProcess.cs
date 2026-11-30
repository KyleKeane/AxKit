using System.ComponentModel;
using System.Diagnostics;
using AxKit.Core;

namespace AxChat.Core;

/// <summary>
/// The llama.cpp server axChat started (SPEC.md CH-10.1, CH-10.2): <c>llama-server.exe</c> as a child with
/// <see cref="LlamaServer.Arguments"/> and <see cref="LlamaServer.Environment"/> and nothing else, in a Windows job of
/// its own (<see cref="ChildJob"/>), so that it and the model processes the router starts end with axChat however axChat
/// ends; <see cref="Stop"/> ends them all at once; <see cref="Ended"/> says when it ended, and <see cref="StopAsked"/>
/// whether <see cref="Stop"/> ended it. Its output is not read: no console window, nothing of what it prints kept (local-system.md
/// D1). Also the reading of a build's <c>--help</c> before each start (<see cref="HelpAsync"/>), and the key: kept for
/// the Windows account with DPAPI (<see cref="ReadOrMakeKey"/>), handed over in a file written for the start and removed
/// once the server answers (<see cref="WriteKeyFile"/>, <see cref="RemoveKeyFile"/>).
/// </summary>
public sealed class ServerProcess : IDisposable
{
    /// <summary>The file of the server's key, kept with DPAPI in axChat's folder of keys.</summary>
    public const string KeyFileName = "llama-server.dpapi";

    /// <summary>How long a build's help may take.</summary>
    public static readonly TimeSpan HelpTime = TimeSpan.FromSeconds(15);

    private readonly Process _process;
    private readonly ChildJob? _job;
    private volatile bool _stopping;

    private ServerProcess(Process process, ChildJob? job)
    {
        _process = process;
        _job = job;
    }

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

    /// <summary>The program's <c>--help</c>, with the clean environment, under <see cref="HelpTime"/>: what it printed, or null when it did not end in time or could not be started.</summary>
    public static async Task<string?> HelpAsync(string program, IReadOnlyDictionary<string, string> environment, CancellationToken stop)
    {
        var start = Start(program, ["--help"], environment);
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

    /// <summary>The server started with exactly the plan's arguments and the environment given; throws <see cref="Win32Exception"/> when Windows cannot start it.</summary>
    public static ServerProcess Launch(LaunchPlan plan, IReadOnlyDictionary<string, string> environment)
    {
        var start = Start(plan.Program, LlamaServer.Arguments(plan), environment);
        start.WorkingDirectory = plan.ModelsFolder;
        // Outside call, program, llama-server: the user's llama-server.exe started by Session, Start the server, as the router
        // of the model folder on 127.0.0.1 alone with the options of local-system.md section 4 and nothing else, the
        // environment without HF_ or LLAMA_ names, in a job that ends it and its model processes with axChat (CH-10).
        var process = new Process { StartInfo = start };
        process.Start();
        var job = ChildJob.TryCreate();
        job?.Add(process);
        var running = new ServerProcess(process, job);
        // A task, not an event: an end that comes before anyone listens is still seen.
        running.Ended = WaitAsync(process);
        return running;
    }

    /// <summary>Ends the server and every model process it started, at once; nothing when it has ended.</summary>
    public void Stop()
    {
        _stopping = true;
        _job?.Terminate();
        try
        {
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or AggregateException)
        {
            // Gone already; the job has ended what was left.
        }
    }

    public void Dispose()
    {
        Stop();
        _job?.Dispose();
        _process.Dispose();
    }

    /// <summary>
    /// The server's key (SPEC.md CH-10.1): the one kept in <paramref name="folder"/> for this Windows account, or a new
    /// one made and kept there; null when none can be kept (a folder that cannot be written), so that no server starts
    /// without a key.
    /// </summary>
    public static string? ReadOrMakeKey(string folder)
    {
        var file = Path.Combine(folder, KeyFileName);
        try
        {
            if (File.Exists(file) && UserSecret.Unprotect(File.ReadAllText(file).Trim()) is { Length: > 0 } kept)
            {
                return kept;
            }

            var key = LlamaServer.NewKey();
            Directory.CreateDirectory(folder);
            SafeFile.WriteAllText(file, UserSecret.Protect(key));
            return key;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>The key in a file of its own for one start (<c>--api-key-file</c>), in this account's folder of temporary files under a random name; its path, or null when it cannot be written.</summary>
    public static string? WriteKeyFile(string key, string folder)
    {
        var path = Path.Combine(folder, "axchat-" + Guid.NewGuid().ToString("N") + ".key");
        try
        {
            File.WriteAllText(path, key + "\n");
            return path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Removes the start's key file; true when it is gone.</summary>
    public static bool RemoveKeyFile(string path)
    {
        try
        {
            File.Delete(path);
            return !File.Exists(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>A start of the program with these arguments, one by one, and this environment alone: no window, no shell, no output kept.</summary>
    private static ProcessStartInfo Start(string program, IReadOnlyList<string> arguments, IReadOnlyDictionary<string, string> environment)
    {
        var start = new ProcessStartInfo(program) { UseShellExecute = false, CreateNoWindow = true };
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
