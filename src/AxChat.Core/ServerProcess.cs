using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using AxKit.Core;

namespace AxChat.Core;

/// <summary>
/// The llama.cpp server axChat started (SPEC.md CH-10.1, CH-10.2, CH-10.6): <c>llama-server.exe</c> as a child with
/// <see cref="LlamaServer.Arguments"/> and <see cref="LlamaServer.Environment"/> and nothing else, its working folder
/// the program's own (never the model folder, from which ggml would load a library, the second look at C2, H1). The
/// program started is the code the user approved (the second and third looks at C3): the program and every library in
/// its folder held and hashed (<see cref="HeldProgram"/>) from the hash to the server's end; started suspended, in its
/// Windows job from its creation (<see cref="ChildJob"/>, <c>PROC_THREAD_ATTRIBUTE_JOB_LIST</c>, a start without one
/// refused), from the held program's native path under Windows' global root (no drive letter of this session); its
/// image checked by the native name Windows recorded at its creation, then by its file identity, its folder's libraries
/// checked to be the ones held, and only then let run (<see cref="StartApproved"/>). It and the model processes the
/// router starts end with axChat however axChat ends; <see cref="Stop"/> ends them all at once; <see cref="Ended"/> says
/// when it ended, and <see cref="StopAsked"/> whether <see cref="Stop"/> ended it; its <see cref="Watchdog"/> watches it
/// from its start. Its output is not read: no console window, nothing of what it prints kept (local-system.md D1). Also
/// the reading of a build's <c>--help</c> before each start (<see cref="HelpAsync"/>), the same start with its output
/// through a pipe, without the key, in a job of its own, under a time limit. The key is a new one for each start, in
/// the environment and in axChat's memory alone, never on disk (the second look at C2, H2, H3).
/// </summary>
public sealed class ServerProcess : IDisposable
{
    /// <summary>How long a build's help may take.</summary>
    public static readonly TimeSpan HelpTime = TimeSpan.FromSeconds(15);

    /// <summary>The words of a start refused because Windows gave no job to hold the server's processes.</summary>
    public const string NoJobWords = "Windows gave no job to hold the server and its model processes, so it was not started";

    /// <summary>The words of a start refused because the process Windows created was not in its job (the third look at C3, M-a).</summary>
    public const string NotInJobWords = "Windows did not put the server program into its job, so it was ended before it ran";

    /// <summary>The words of a start refused because the program Windows was about to run was not the file approved (the second look at C3, H1).</summary>
    public const string NotTheApprovedWords = "The program Windows started was not the file you approved, so it was ended before it ran";

    /// <summary>The words of a start refused because Windows did not say which file the program is.</summary>
    public const string NoIdentityWords = "Windows did not say which file the server program is, so axChat cannot check that the program it starts is the one you approved";

    /// <summary>The words of a start refused because the libraries of the program's folder changed after they were held and hashed.</summary>
    public const string LibrariesChangedWords = "A library was added to the server program's folder after its check, so it was ended before it ran; Start the server asks about it";

    /// <summary>The words of a start refused because the program's folder could not be read for its libraries after the check (the last look at C3c, L1).</summary>
    public const string FolderUnreadableWords = "Windows did not let axChat read the server program's folder after its check, so axChat cannot tell that its libraries are the ones approved, and it was ended before it ran";

    /// <summary>The words of a start refused because the suspended process was ended from outside before it ran (the third look at C3, a Low).</summary>
    public const string EndedBeforeRunWords = "The server program was ended by something outside axChat before it ran, so it was not started";

    /// <summary>The words of the help's start that Windows refused.</summary>
    public const string HelpNotStartedWords = "Windows did not start the server program for its --help, so axChat cannot check its options";

    /// <summary><c>STATUS_DLL_NOT_FOUND</c>: the exit code of a program whose library Windows' loader did not find (the last look at C3c, L2).</summary>
    public const int LibraryNotFoundCode = unchecked((int)0xC0000135);

    /// <summary>The words of an end with <see cref="LibraryNotFoundCode"/>: no window of Windows' own says it (the start is made with critical errors failed, not shown).</summary>
    public const string LibraryNotFoundWords = "A library the server program needs was not found: a library it loads must be in its own folder, where it joins your approval; Windows' own folders are the only others searched";

    /// <summary>Every refusal of a start in words of its own, which the window says as they are.</summary>
    public static readonly IReadOnlySet<string> RefusalWords = new HashSet<string>(StringComparer.Ordinal)
    {
        NoJobWords, NotInJobWords, NotTheApprovedWords, NoIdentityWords, LibrariesChangedWords, FolderUnreadableWords, EndedBeforeRunWords,
    };

    /// <summary>The words of an end by itself with its exit code: <see cref="LibraryNotFoundWords"/> for a library not found, else the code.</summary>
    public static string EndWords(int code) =>
        code == LibraryNotFoundCode ? LibraryNotFoundWords : $"code {code}";

    /// <summary>The most of a help's output read; the rest is dropped (b12810's is 64 KB).</summary>
    private const int MostHelp = 4 * 1024 * 1024;

    /// <summary>How long the help's pipe is read after the program ended, for what is in it.</summary>
    private static readonly TimeSpan Drain = TimeSpan.FromMilliseconds(500);

    private readonly Process _process;
    private readonly ChildJob _job;
    private readonly HeldProgram _held;
    private volatile bool _stopping;

    private ServerProcess(Process process, ChildJob job, HeldProgram held, LaunchPlan plan)
    {
        _process = process;
        _job = job;
        _held = held;
        Program = plan.Program;
        Port = plan.Port;
    }

    /// <summary>The program started, as the user chose it and approved it (SPEC.md CH-10.6).</summary>
    public string Program { get; }

    /// <summary>The native path of the approved program, held while the server runs: every process of its job was created from it, or is Windows' console host (<see cref="ServerWatch.CheckPrograms"/>).</summary>
    public string ApprovedImage => _held.NtPath;

    /// <summary>The names of the libraries held with the program, which the watchdog compares with its folder (<see cref="ServerWatch.CheckLibraries"/>).</summary>
    public IReadOnlySet<string> Libraries => _held.Libraries;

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

    /// <summary>The names of the libraries in the program's folder now (<see cref="HeldProgram.LibrariesNow"/>); throws when the folder cannot be read.</summary>
    public IReadOnlyList<string> LibrariesNow() => _held.LibrariesNow();

    /// <summary>
    /// The program's <c>--help</c>, started as the server is (<see cref="StartApproved"/>: suspended, in a job of its own
    /// from its creation, from the held program's native path, checked before it runs), its output through a pipe it
    /// alone inherits, with <paramref name="environment"/> (the start's without its key, the second look at C3, L1),
    /// under <see cref="HelpTime"/>, the job ending whatever it started: what it printed, or the reason there is nothing
    /// to read in words true of the help (it did not end in time, Windows did not start it, gave it no job, or a
    /// refusal of <see cref="RefusalWords"/>).
    /// </summary>
    public static async Task<(string? Help, string? Problem)> HelpAsync(HeldProgram held, IReadOnlyDictionary<string, string> environment, CancellationToken stop)
    {
        using var job = ChildJob.TryCreate();
        if (job is null)
        {
            return (null, "Windows gave no job to hold the server program's --help, so axChat cannot check its options");
        }

        using var pipe = new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.Inheritable);
        Process process;
        try
        {
            process = StartApproved(held.StartPath, held, ["--help"], environment, job, pipe.ClientSafePipeHandle.DangerousGetHandle());
        }
        catch (InvalidOperationException ex) when (RefusalWords.Contains(ex.Message))
        {
            return (null, ex.Message);
        }
        catch (Win32Exception)
        {
            return (null, HelpNotStartedWords);
        }
        finally
        {
            // The program has its own copy of the pipe's end, or none was made: the pipe ends when the program and
            // what it started end.
            pipe.DisposeLocalCopyOfClientHandle();
        }

        using (process)
        {
            var output = new MemoryStream();
            var read = ReadAsync(pipe, output);
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
            limit.CancelAfter(HelpTime);
            try
            {
                await process.WaitForExitAsync(limit.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                job.Terminate();
                stop.ThrowIfCancellationRequested();
                return (null, $"The server program did not answer its --help within {HelpTime.TotalSeconds:0} seconds, so axChat cannot check its options");
            }

            // What it printed is in the pipe; a program it started may still hold the pipe open, so the read gets a
            // moment and then the job ends what is left.
            await Task.WhenAny(read, Task.Delay(Drain, CancellationToken.None)).ConfigureAwait(false);
            job.Terminate();
            if (ExitCode(process) == LibraryNotFoundCode)
            {
                // L2: the loader did not find a library; said as that, not as a help without options.
                return (null, LibraryNotFoundWords);
            }

            lock (output)
            {
                return (Encoding.UTF8.GetString(output.GetBuffer(), 0, (int)output.Length), null);
            }
        }
    }

    /// <summary>
    /// The server started from the held, approved code <paramref name="held"/> with exactly the plan's arguments and the
    /// environment given (<see cref="StartApproved"/>), in a job from its creation, and watched from that moment
    /// (<see cref="Watchdog"/>), which stops it at a violation and hands the violation to <paramref name="violated"/> on
    /// its own thread. The server keeps <paramref name="held"/> until it is disposed. Throws <see cref="Win32Exception"/>
    /// when Windows cannot start it, and <see cref="InvalidOperationException"/> with words of <see cref="RefusalWords"/>
    /// (nothing of the program has run then); the caller still owns <paramref name="held"/> after a throw.
    /// </summary>
    public static ServerProcess Launch(LaunchPlan plan, HeldProgram held, IReadOnlyDictionary<string, string> environment, Action<WatchViolation> violated)
    {
        var job = ChildJob.TryCreate() ?? throw new InvalidOperationException(NoJobWords);
        Process process;
        try
        {
            process = StartApproved(held.StartPath, held, LlamaServer.Arguments(plan), environment, job);
        }
        catch
        {
            job.Dispose();
            throw;
        }

        var running = new ServerProcess(process, job, held, plan);
        // A task, not an event: an end that comes before anyone listens is still seen.
        running.Ended = WaitAsync(process);
        running.Watchdog = new Watchdog(running, violated);
        return running;
    }

    /// <summary>
    /// The program at <paramref name="startPath"/> (the held program's <see cref="HeldProgram.StartPath"/>; a test gives
    /// another) created suspended and in <paramref name="job"/> from its creation (no window, the arguments one by one,
    /// this environment alone, its own folder its working folder; no handle of axChat's inherited but
    /// <paramref name="output"/>, given, the help's pipe, as its standard output and error). Before it runs: the native
    /// name Windows recorded for its image is the held program's (<see cref="ProgramFile.IsSameImage"/>) and the file of
    /// that name is the held one by its identity, else <see cref="NotTheApprovedWords"/> (and
    /// <see cref="NoIdentityWords"/> when Windows will not say); it is in the job, else <see cref="NotInJobWords"/>; the
    /// folder's libraries are the ones held, else <see cref="LibrariesChangedWords"/>; any of these ends it before it ran.
    /// Then it is let run. Throws <see cref="Win32Exception"/> when Windows cannot create it, and
    /// <see cref="InvalidOperationException"/> with words of <see cref="RefusalWords"/>.
    /// </summary>
    public static Process StartApproved(string startPath, HeldProgram held, IReadOnlyList<string> arguments, IReadOnlyDictionary<string, string> environment, ChildJob job, nint output = 0)
    {
        var commandLine = new StringBuilder(SystemPrograms.QuoteArgument(startPath));
        foreach (var argument in arguments)
        {
            commandLine.Append(' ').Append(SystemPrograms.QuoteArgument(argument));
        }

        var jobHandle = job.Handle;
        if (jobHandle == 0)
        {
            throw new InvalidOperationException(NoJobWords);
        }

        // The job, the loader's mitigation and, for the help, its pipe.
        var count = output == 0 ? 2 : 3;
        nint size = 0;
        InitializeProcThreadAttributeList(0, count, 0, ref size);
        var list = Marshal.AllocHGlobal(size);
        var jobs = Marshal.AllocHGlobal(IntPtr.Size);
        var handles = Marshal.AllocHGlobal(IntPtr.Size);
        var mitigation = Marshal.AllocHGlobal(sizeof(ulong));
        ProcessInformation started;
        try
        {
            if (!InitializeProcThreadAttributeList(list, count, 0, ref size))
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }

            try
            {
                Marshal.WriteIntPtr(jobs, jobHandle);
                Marshal.WriteIntPtr(handles, output);
                Marshal.WriteInt64(mitigation, PreferSystem32Always);
                // The last look at C3c, M2: a library the loader finds by its name is taken from Windows' own folder
                // before the program's, so one added to the program's folder after the check, named as one of Windows',
                // is not the one loaded.
                if (!UpdateProcThreadAttribute(list, 0, JobList, jobs, IntPtr.Size, 0, 0)
                    || !UpdateProcThreadAttribute(list, 0, MitigationPolicy, mitigation, sizeof(ulong), 0, 0)
                    || (output != 0 && !UpdateProcThreadAttribute(list, 0, HandleList, handles, IntPtr.Size, 0, 0)))
                {
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
                }

                var startup = new StartupInfoEx
                {
                    Startup = new StartupInfo
                    {
                        Size = Marshal.SizeOf<StartupInfoEx>(),
                        Flags = output == 0 ? 0 : UseStandardHandles,
                        StandardOutput = output,
                        StandardError = output,
                    },
                    AttributeList = list,
                };
                // The last look at C3c, L2: the child inherits this error mode, so a library it does not find ends it
                // with its code and shows no window of Windows' own; this process's mode is as it was right after.
                var mode = GetErrorMode();
                bool created;
                try
                {
                    SetErrorMode(mode | FailCriticalErrors);
                    // Outside call, program, llama-server: the user's llama-server.exe, the code he approved held unchanged, started
                    // suspended in the job that ends it and its model processes with axChat, from its native path under Windows'
                    // global root: by Session, Start the server as the router of the model folder on 127.0.0.1 alone with the
                    // options of local-system.md section 4 and nothing else, its key and the allowed names alone in its
                    // environment; and with --help alone before each start, without the key, its output through a pipe it alone
                    // inherits, so that a start with an option the build does not know is refused with the reason (CH-10, CH-10.2,
                    // CH-10.6). It runs only once its image is checked to be the approved file.
                    created = CreateProcessW(startPath, commandLine, 0, 0, output != 0, CreateSuspended | CreateNoWindow | CreateUnicodeEnvironment | ExtendedStartupInfoPresent,
                        EnvironmentBlock(environment), ProgramFile.StartFolder(startPath), ref startup, out started);
                }
                finally
                {
                    SetErrorMode(mode);
                }

                if (!created)
                {
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
                }
            }
            finally
            {
                DeleteProcThreadAttributeList(list);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(mitigation);
            Marshal.FreeHGlobal(handles);
            Marshal.FreeHGlobal(jobs);
            Marshal.FreeHGlobal(list);
        }

        try
        {
            var refusal = Refusal(ProgramFile.ImageOf(started.Process), held, job.Holds(started.Process), LibrariesNowOrNull(held));
            if (refusal is not null)
            {
                throw new InvalidOperationException(refusal);
            }

            Process process;
            try
            {
                process = Process.GetProcessById(started.ProcessId);
                // Opened now, while the suspended process holds its id: the wait for its end and its exit code are this one's.
                _ = process.SafeHandle;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                throw new InvalidOperationException(EndedBeforeRunWords);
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
            // Ended, and waited for, so that nothing of it is left in its job when the refusal is said.
            TerminateProcess(started.Process, 1);
            WaitForSingleObject(started.Process, EndWait);
            throw;
        }
        finally
        {
            CloseHandle(started.Thread);
            CloseHandle(started.Process);
        }
    }

    /// <summary>
    /// Why a created, suspended process may not run, or null: <paramref name="image"/> what Windows said of its image
    /// (ended: <see cref="EndedBeforeRunWords"/>; unreadable: <see cref="NoIdentityWords"/>; another name, or the file
    /// of the name not the held one: <see cref="NotTheApprovedWords"/>), <paramref name="inJob"/> whether it is in its
    /// job, <paramref name="librariesNow"/> the folder's libraries now (null when the folder could not be read).
    /// </summary>
    public static string? Refusal(ProcessImage image, HeldProgram held, bool inJob, IReadOnlyList<string>? librariesNow)
    {
        if (image.State == ImageState.Ended)
        {
            return EndedBeforeRunWords;
        }

        if (image.State != ImageState.Named)
        {
            return NoIdentityWords;
        }

        if (!ProgramFile.IsSameImage(image.Name, held.NtPath))
        {
            return NotTheApprovedWords;
        }

        // The second condition, at the start alone (the third look at C3, H-b): the file of that name is the held one.
        if (ProgramFile.IdentityOfImage(image.Name) is not { } identity)
        {
            return NoIdentityWords;
        }

        if (identity != held.Identity)
        {
            return NotTheApprovedWords;
        }

        return !inJob ? NotInJobWords
            : librariesNow is null ? FolderUnreadableWords
            : !held.Libraries.SetEquals(librariesNow) ? LibrariesChangedWords
            : null;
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

    /// <summary>Ends the server and every model process it started, at once, and its watchdog; nothing when it has ended.</summary>
    public void Stop()
    {
        _stopping = true;
        Watchdog?.Dispose();
        _job.Terminate();
        Kill(_process);
    }

    /// <summary>Ends the server, closes its job and lets the approved files go.</summary>
    public void Dispose()
    {
        Stop();
        _job.Dispose();
        _process.Dispose();
        _held.Dispose();
    }

    private static IReadOnlyList<string>? LibrariesNowOrNull(HeldProgram held)
    {
        try
        {
            return held.LibrariesNow();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The help's pipe read to its end, at most <see cref="MostHelp"/> bytes kept; ends without a word when the pipe breaks or is let go.</summary>
    private static async Task ReadAsync(Stream pipe, MemoryStream output)
    {
        var buffer = new byte[16384];
        try
        {
            while (await pipe.ReadAsync(buffer).ConfigureAwait(false) is var count and > 0)
            {
                lock (output)
                {
                    output.Write(buffer, 0, (int)Math.Min(count, Math.Max(0, MostHelp - output.Length)));
                }
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException or OperationCanceledException)
        {
            // Ended, or nothing more can be read: what was read stays.
        }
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
    private const uint ExtendedStartupInfoPresent = 0x80000;
    private const int UseStandardHandles = 0x100;

    /// <summary>How long a refused start waits for its process to be gone, in milliseconds.</summary>
    private const uint EndWait = 5000;

    /// <summary><c>PROC_THREAD_ATTRIBUTE_JOB_LIST</c>: the jobs the process is in from its creation.</summary>
    private const nint JobList = 0x2000D;

    /// <summary><c>PROC_THREAD_ATTRIBUTE_HANDLE_LIST</c>: the only handles the process inherits.</summary>
    private const nint HandleList = 0x20002;

    /// <summary><c>PROC_THREAD_ATTRIBUTE_MITIGATION_POLICY</c>: the process's mitigations from its creation.</summary>
    private const nint MitigationPolicy = 0x20007;

    /// <summary><c>PROCESS_CREATION_MITIGATION_POLICY_IMAGE_LOAD_PREFER_SYSTEM32_ALWAYS_ON</c>: a library found by its name is taken from System32 first.</summary>
    public const long PreferSystem32Always = 1L << 60;

    /// <summary><c>SEM_FAILCRITICALERRORS</c>: no window of Windows' own for a critical error, a missing library among them.</summary>
    private const uint FailCriticalErrors = 0x1;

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
    private struct StartupInfoEx
    {
        public StartupInfo Startup;
        public nint AttributeList;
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
        uint flags, char[] environment, string? directory, ref StartupInfoEx startup, out ProcessInformation information);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool InitializeProcThreadAttributeList(nint list, int count, int flags, ref nint size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool UpdateProcThreadAttribute(nint list, int flags, nint attribute, nint value, nint size, nint previous, nint returned);

    [DllImport("kernel32.dll")]
    private static extern void DeleteProcThreadAttributeList(nint list);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint ResumeThread(nint thread);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateProcess(nint process, uint exitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(nint handle, uint milliseconds);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);

    [DllImport("kernel32.dll")]
    private static extern uint GetErrorMode();

    [DllImport("kernel32.dll")]
    private static extern uint SetErrorMode(uint mode);
}
