using System.Runtime.InteropServices;

namespace AxChat.Core;

/// <summary>
/// The watchdog of the llama.cpp server axChat started (docs/axChat/local-system.md section 6; SPEC.md CH-10.6): from
/// the start to the end, every <see cref="Interval"/> on a timer's thread (never the window's, root rule 3), the
/// processes of the server's job (<see cref="ServerProcess.ProcessIds"/>), Windows' socket tables
/// (<see cref="SocketTable.ReadAll"/>) and each process's program are read and checked (<see cref="ServerWatch"/>). At
/// the first violation the server and every process of its job are stopped at once, from this thread, and the
/// violation handed to the window, which says it; the watchdog then checks no more. A quiet check says nothing; its
/// state is read on demand (<see cref="Checks"/>, <see cref="LastCheck"/>, <see cref="Processes"/>,
/// <see cref="Violation"/>; Session, Safety).
/// </summary>
public sealed class Watchdog : IDisposable
{
    /// <summary>How often the watchdog checks.</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

    /// <summary>Windows' console host, which Windows starts for a console program without a window, and so may stand in the job.</summary>
    public static readonly string ConsoleHost = Path.Combine(Environment.SystemDirectory, "conhost.exe");

    private readonly ServerProcess _server;
    private readonly Action<WatchViolation> _violated;
    private readonly Timer _timer;
    private readonly object _gate = new();
    private int _busy;
    private volatile bool _ended;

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

    /// <summary>The state as words for Session, Safety: running, how many checks, how long ago the last, how many processes; or what stopped it.</summary>
    public string StateWords(DateTime now)
    {
        lock (_gate)
        {
            if (Violation is { } violation)
            {
                return "The watchdog stopped llama.cpp's server: " + violation.Words;
            }

            return LastCheck is not { } last
                ? "The watchdog is watching llama.cpp's server; its first check is coming"
                : $"The watchdog is watching llama.cpp's server: {Checks} {(Checks == 1 ? "check" : "checks")}, the last {Math.Max(0, (int)(now - last).TotalSeconds)} seconds ago, {Processes} {(Processes == 1 ? "process" : "processes")}, each listening on 127.0.0.1 alone and connected to nothing outside this computer";
        }
    }

    /// <summary>
    /// Once the server has answered its health, before anything is sent to it with its key (the second look at C2, M3):
    /// the checks of a tick, and that a process of its job listens on its port; true when it does and nothing was
    /// wrong, else the server is stopped and the violation handed on as at a tick. Off the window's thread.
    /// </summary>
    public bool Serving()
    {
        while (Interlocked.Exchange(ref _busy, 1) == 1)
        {
            Thread.Sleep(10);
        }

        try
        {
            return !_ended && Check(serving: true);
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        finally
        {
            Volatile.Write(ref _busy, 0);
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
            Check(serving: false);
        }
        catch (InvalidOperationException)
        {
            // The server was disposed while this check ran: it has ended, and there is nothing left to watch.
        }
        finally
        {
            Volatile.Write(ref _busy, 0);
        }
    }

    /// <summary>One check; with <paramref name="serving"/> also that the job listens on its port. False when it found a violation, which has stopped the server.</summary>
    private bool Check(bool serving)
    {
        var ids = _server.ProcessIds();
        if (ids.Count == 0)
        {
            return !serving;
        }

        var job = ids.ToHashSet();
        var rows = SocketTable.ReadAll();
        var violation = rows is null
            ? new WatchViolation(WatchProblem.Unreadable, 0, 0, string.Empty)
            : ServerWatch.Check(rows, job, _server.Id, _server.Port)
              ?? (serving ? ServerWatch.CheckServes(rows, job, _server.Port) : null)
              ?? ServerWatch.CheckPrograms(Programs(ids), _server.Program, ConsoleHost);
        if (_ended)
        {
            return false;
        }

        lock (_gate)
        {
            Processes = ids.Count;
            LastCheck = DateTime.Now;
            if (violation is null)
            {
                Checks++;
                return true;
            }

            Violation = violation;
            _ended = true;
        }

        _server.Stop();
        _violated(violation);
        return false;
    }

    /// <summary>The program of each process, by its id; null for one that has ended or cannot be asked.</summary>
    private static Dictionary<int, string?> Programs(IReadOnlyList<int> ids)
    {
        var programs = new Dictionary<int, string?>();
        foreach (var id in ids)
        {
            programs[id] = ProgramOf(id);
        }

        return programs;
    }

    private static string? ProgramOf(int id)
    {
        var process = OpenProcess(QueryLimitedInformation, false, id);
        if (process == 0)
        {
            return null;
        }

        try
        {
            var name = new char[32768];
            var size = name.Length;
            return QueryFullProcessImageNameW(process, 0, name, ref size) ? new string(name, 0, size) : null;
        }
        finally
        {
            CloseHandle(process);
        }
    }

    private const uint QueryLimitedInformation = 0x1000;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint access, bool inherit, int id);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool QueryFullProcessImageNameW(nint process, int flags, char[] name, ref int size);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);
}
