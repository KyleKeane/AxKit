namespace AxChat.Core;

/// <summary>
/// The watchdog of the llama.cpp server axChat started (docs/axChat/local-system.md section 6; SPEC.md CH-10.6): from
/// the start to the end, every <see cref="Interval"/> on a timer's thread (never the window's, root rule 3), the
/// processes of the server's job (<see cref="ServerProcess.ProcessIds"/>), Windows' socket tables
/// (<see cref="SocketTable.ReadAll"/>), the libraries of the approved program's folder
/// (<see cref="ServerProcess.LibrariesNow"/>) and the native name each process was created from
/// (<see cref="ProgramFile.ImageOf(int)"/>) are read and checked (<see cref="ServerWatch"/>). At the first violation the server and every process of its job are stopped
/// at once, from this thread, and the violation handed to the window, which says it; the watchdog then checks no more.
/// Whatever a check cannot read, and any error in a check, is a violation too (the second look at C3, H5, M4, L5; a
/// process whose name Windows will not say at once since the third look, H-c):
/// the watchdog never passes a check it could not make. A quiet check says nothing; its state is read on demand
/// (<see cref="Checks"/>, <see cref="LastCheck"/>, <see cref="Processes"/>, <see cref="Violation"/>; Session, Safety).
/// It sees what is there at its checks, no more (<see cref="Limits"/>).
/// </summary>
public sealed class Watchdog : IDisposable
{
    /// <summary>How often the watchdog checks.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

    /// <summary>Windows' console host, which Windows starts for a console program without a window, and so may stand in the job.</summary>
    public static readonly string ConsoleHost = Path.Combine(Environment.SystemDirectory, "conhost.exe");

    /// <summary>What the checks saw, said by Session, Safety while nothing was wrong: exactly what is checked (the second look at C3, M2, M3).</summary>
    public const string Seen = "at its checks, every 2 seconds, it saw no listener but 127.0.0.1 or ::1 and no connection outside this computer";

    /// <summary>
    /// What the watchdog cannot see, said with <see cref="Seen"/>: only the operating system covers it (the threat model
    /// of 2026-11-30, local-system.md section 6: code already running inside the server with the user's own rights can
    /// defeat any check the same account makes).
    /// </summary>
    public const string Limits = "A connection that opens and closes between two checks, a name looked up through Windows, a process started outside its job, a library added and loaded between two checks, or a library added in the moment between the check before the start and its load is not seen, and code already running inside the server can hide from any check: the firewall rule or a sandbox, your decision, covers those";

    /// <summary>The native path of Windows' console host, as a process created from it is named (<see cref="ProgramFile.ImageOf(int)"/>); null when Windows gives none.</summary>
    private static readonly Lazy<string?> ConsoleHostName = new(() =>
    {
        try
        {
            using var host = File.OpenHandle(ConsoleHost, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return ProgramFile.NtPath(host);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    });

    private readonly ServerProcess _server;
    private readonly Action<WatchViolation> _violated;
    private readonly Timer _timer;
    private readonly object _gate = new();
    private int _busy;
    private volatile bool _ended;

    /// <summary>How many processes the check being made listed.</summary>
    private int _listed;

    /// <summary>Starts watching <paramref name="server"/> at once; <paramref name="violated"/> is called on the timer's thread, once, after the server was stopped.</summary>
    public Watchdog(ServerProcess server, Action<WatchViolation> violated)
    {
        _server = server;
        _violated = violated;
        _timer = new Timer(_ => Tick(), null, TimeSpan.Zero, Interval);
    }

    /// <summary>How many checks have passed.</summary>
    public int Checks { get; private set; }

    /// <summary>When the last check was made, in local time; null before the first.</summary>
    public DateTime? LastCheck { get; private set; }

    /// <summary>How many processes the last check saw in the server's job.</summary>
    public int Processes { get; private set; }

    /// <summary>The violation that stopped the server; null while none was found.</summary>
    public WatchViolation? Violation { get; private set; }

    /// <summary>Checks no more; nothing is said.</summary>
    public void Dispose()
    {
        _ended = true;
        _timer.Dispose();
    }

    /// <summary>The state as words for Session, Safety: running, how many checks, how long ago the last, how many processes, what it saw and what it cannot see; or what stopped it.</summary>
    public string StateWords(DateTime now)
    {
        lock (_gate)
        {
            if (Violation is { } violation)
            {
                return char.ToUpperInvariant(violation.StoppedBy[0]) + violation.StoppedBy[1..] + " stopped llama.cpp's server: " + violation.Words;
            }

            return LastCheck is not { } last
                ? "The watchdog is watching llama.cpp's server; its first check is coming. " + Limits
                : WatchingWords(Checks, Math.Max(0, (int)(now - last).TotalSeconds), Processes);
        }
    }

    /// <summary>The words of a watchdog that watches and found nothing wrong: its checks, how long ago the last, its processes, <see cref="Seen"/> and <see cref="Limits"/>.</summary>
    public static string WatchingWords(int checks, int secondsAgo, int processes) =>
        $"The watchdog is watching llama.cpp's server: {checks} {(checks == 1 ? "check" : "checks")}, the last {secondsAgo} seconds ago, {processes} {(processes == 1 ? "process" : "processes")}; {Seen}. {Limits}";

    /// <summary>
    /// Once the server has answered its health, before anything is sent to it with its key (the second look at C2, M3):
    /// the checks of a tick, and that a process of its job listens on its port; true when it does and nothing was
    /// wrong, else the server is stopped and the violation, marked as the start's (<see cref="WatchViolation.AtStart"/>),
    /// handed on as at a tick. False without a violation only when the server has ended or was stopped meanwhile. Off
    /// the window's thread.
    /// </summary>
    public bool Serving()
    {
        while (Interlocked.Exchange(ref _busy, 1) == 1)
        {
            Thread.Sleep(10);
        }

        try
        {
            return !_ended && Run(serving: true);
        }
        finally
        {
            Volatile.Write(ref _busy, 0);
        }
    }

    /// <summary>
    /// A check's words for whatever it threw (the second look at C3, L5): the result of <paramref name="check"/>, or
    /// <see cref="WatchProblem.CheckFailed"/> when it threw anything at all, so that an error never passes a check.
    /// </summary>
    public static WatchViolation? Guarded(Func<WatchViolation?> check)
    {
        try
        {
            return check();
        }
        catch (Exception)
        {
            return new WatchViolation(WatchProblem.CheckFailed, 0, 0, string.Empty);
        }
    }

    private void Tick()
    {
        if (_ended || Interlocked.Exchange(ref _busy, 1) == 1)
        {
            return;
        }

        try
        {
            Run(serving: false);
        }
        finally
        {
            Volatile.Write(ref _busy, 0);
        }
    }

    /// <summary>One check; with <paramref name="serving"/> also that the job listens on its port. False when it found a violation, which has stopped the server, or when the server has ended.</summary>
    private bool Run(bool serving)
    {
        var ended = false;
        var violation = Guarded(() => Check(serving, out ended));
        if (_ended)
        {
            // Disposed while this check ran: the server was stopped, and there is nothing left to watch or say.
            return false;
        }

        if (ended)
        {
            return !serving;
        }

        lock (_gate)
        {
            Processes = _listed;
            LastCheck = DateTime.Now;
            if (violation is null)
            {
                Checks++;
                return true;
            }

            violation = violation with { AtStart = serving };
            Violation = violation;
            _ended = true;
        }

        _server.Stop();
        _violated(violation);
        return false;
    }

    /// <summary>The first violation of one check, or null; <paramref name="ended"/> when the server has ended and its job is empty, which is no violation.</summary>
    private WatchViolation? Check(bool serving, out bool ended)
    {
        ended = false;
        var ids = _server.ProcessIds();
        _listed = ids?.Count ?? 0;
        var exited = _server.HasExited;
        if (ids is { Count: 0 } && exited)
        {
            ended = true;
            return null;
        }

        if (ServerWatch.CheckList(ids, exited) is { } unlisted)
        {
            return unlisted;
        }

        var job = ids!.ToHashSet();
        if (SocketTable.ReadAll() is not { } rows)
        {
            return new WatchViolation(WatchProblem.Unreadable, 0, 0, string.Empty);
        }

        if ((ServerWatch.Check(rows, job, _server.Id, _server.Port) ?? (serving ? ServerWatch.CheckServes(rows, job, _server.Port) : null)) is { } found)
        {
            return found;
        }

        if (ServerWatch.CheckLibraries(_server.LibrariesNow(), _server.Libraries) is { } library)
        {
            return library;
        }

        var programs = new Dictionary<int, ProcessImage>();
        foreach (var id in ids!)
        {
            programs[id] = ProgramFile.ImageOf(id);
        }

        return ServerWatch.CheckPrograms(programs, _server.ApprovedImage, ConsoleHostName.Value);
    }
}
