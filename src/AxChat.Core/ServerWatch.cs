using System.Net;

namespace AxChat.Core;

/// <summary>What the watchdog found wrong (docs/axChat/local-system.md section 6).</summary>
public enum WatchProblem
{
    /// <summary>A process of the server waits on an address other than 127.0.0.1 or ::1, where others could reach it.</summary>
    WaitsOutside,

    /// <summary>A process of the server holds a connection to an address that is not this computer's loopback.</summary>
    ConnectsOutside,

    /// <summary>A program outside axChat and the server holds a connection to a model process, which only the router talks to.</summary>
    ForeignClient,

    /// <summary>A process of the server's job is not the program the user approved.</summary>
    OtherProgram,

    /// <summary>A program outside the job listens on the port the server was given, or nothing of the job does once the server has answered: what answered may not be the server.</summary>
    PortTaken,

    /// <summary>Windows did not give its tables of sockets, so nothing could be checked.</summary>
    Unreadable,

    /// <summary>Once it answered, the server answered a request without its key (asked once, at the start).</summary>
    TakesNoKey,
}

/// <summary>
/// One violation the watchdog found: its kind, the process, the port and the address where they belong to it. The
/// words said to the user (<see cref="Words"/>) name the address, which is the user's own computer's; the words of the
/// log (<see cref="LogWords"/>) are fixed words with numbers only (SPEC.md CH-7.4).
/// </summary>
public sealed record WatchViolation(WatchProblem Problem, int ProcessId, int Port, string Address)
{
    /// <summary>What was wrong, after "llama.cpp's server was stopped: ".</summary>
    public string Words => Problem switch
    {
        WatchProblem.WaitsOutside => $"one of its processes took connections on {Address}, port {Port}, where other computers could reach it; it may listen on 127.0.0.1 alone",
        WatchProblem.ConnectsOutside => $"one of its processes held a connection to {Address}, port {Port}, an address outside this computer's loopback",
        WatchProblem.ForeignClient => $"a program outside axChat, process {ProcessId}, connected to one of its model processes, port {Port}",
        WatchProblem.OtherProgram => $"its job held a program other than the llama-server you approved, process {ProcessId}",
        WatchProblem.PortTaken when ProcessId != 0 => $"another program, process {ProcessId}, listens on its port {Port}; nothing was sent to it",
        WatchProblem.PortTaken => $"none of its processes listens on its port {Port}, so what answered there may be another program; nothing was sent to it",
        WatchProblem.TakesNoKey => $"it answered a request without its key on port {Port}, so any program on this computer could have used it; nothing was sent to it",
        _ => "Windows did not give its table of connections, so the watchdog could not check it",
    };

    /// <summary>The log's line: fixed words and numbers.</summary>
    public string LogWords => $"{Problem}, process {ProcessId}, port {Port}";
}

/// <summary>
/// The watchdog's decision (docs/axChat/local-system.md section 6; SPEC.md CH-10.6), pure: from the rows of Windows'
/// socket tables (<see cref="SocketTable"/>) and the processes of the server's job, the first violation or none. A
/// process of the job waits (a TCP listener, a UDP socket) on 127.0.0.1 or ::1 alone, and holds a connection to this
/// computer's loopback alone; no process outside the job holds a connection to a port a model process listens on (only
/// the router talks to them; a second guard behind their key, the second look at C2, H2), nor listens on the server's
/// port; every process of the job runs the approved program
/// (<see cref="CheckPrograms"/>). The rows of other processes are read only for that third rule.
/// </summary>
public static class ServerWatch
{
    /// <summary>
    /// The first violation in the rows, or null: <paramref name="job"/> the ids of the server's job,
    /// <paramref name="server"/> the router's own id, <paramref name="port"/> the port it was given (a program outside
    /// the job that listens on it could take what is meant for the server, the second look at C2, M3).
    /// </summary>
    public static WatchViolation? Check(IReadOnlyList<SocketRow> rows, IReadOnlySet<int> job, int server, int port)
    {
        if (rows.FirstOrDefault(row => row.Protocol == SocketProtocol.Tcp && row.State == SocketTable.Listen && row.LocalPort == port && row.ProcessId != 0
                && !job.Contains(row.ProcessId) && (IsLoopback(row.Local) || IsUnspecified(row.Local))) is { } taken)
        {
            return new WatchViolation(WatchProblem.PortTaken, taken.ProcessId, port, Said(taken.Local));
        }

        var modelPorts = new HashSet<int>();
        foreach (var row in rows.Where(row => job.Contains(row.ProcessId)))
        {
            if (row.Waits)
            {
                if (!IsOwnAddress(row.Local))
                {
                    return new WatchViolation(WatchProblem.WaitsOutside, row.ProcessId, row.LocalPort, Said(row.Local));
                }

                if (row.Protocol == SocketProtocol.Tcp && row.ProcessId != server)
                {
                    modelPorts.Add(row.LocalPort);
                }

                continue;
            }

            if (!IsUnspecified(row.Remote) && !IsLoopback(row.Remote))
            {
                return new WatchViolation(WatchProblem.ConnectsOutside, row.ProcessId, row.RemotePort, Said(row.Remote));
            }

            if (!IsLoopback(row.Local))
            {
                return new WatchViolation(WatchProblem.ConnectsOutside, row.ProcessId, row.LocalPort, Said(row.Local));
            }
        }

        // A connection's owner outside the job, to a model process's port on this computer (id 0: a connection that
        // has ended and waits out its time, owned by no process).
        foreach (var row in rows)
        {
            if (row.Protocol == SocketProtocol.Tcp && !row.Waits && row.ProcessId != 0 && !job.Contains(row.ProcessId)
                && IsLoopback(row.Remote) && modelPorts.Contains(row.RemotePort))
            {
                return new WatchViolation(WatchProblem.ForeignClient, row.ProcessId, row.RemotePort, Said(row.Remote));
            }
        }

        return null;
    }

    /// <summary>
    /// Once the server has answered its health (SPEC.md CH-10.6; the second look at C2, M3): a process of its job
    /// listens on 127.0.0.1 at its port, else the violation <see cref="WatchProblem.PortTaken"/> (no process named), so
    /// that the key is never sent to what answered in its place.
    /// </summary>
    public static WatchViolation? CheckServes(IReadOnlyList<SocketRow> rows, IReadOnlySet<int> job, int port) =>
        rows.Any(row => row.Protocol == SocketProtocol.Tcp && row.State == SocketTable.Listen && row.LocalPort == port && job.Contains(row.ProcessId) && row.Local.Equals(IPAddress.Loopback))
            ? null
            : new WatchViolation(WatchProblem.PortTaken, 0, port, LlamaServer.Host);

    /// <summary>
    /// The first process of the job whose program is not <paramref name="approved"/> (any case), or null; a process
    /// whose program could not be read (null: it has ended) is passed over, and so is Windows' console host
    /// (<paramref name="consoleHost"/>), which Windows starts for a console program without a window.
    /// </summary>
    public static WatchViolation? CheckPrograms(IReadOnlyDictionary<int, string?> programs, string approved, string consoleHost)
    {
        foreach (var (id, program) in programs.OrderBy(pair => pair.Key))
        {
            if (program is not null && !Same(program, approved) && !Same(program, consoleHost))
            {
                return new WatchViolation(WatchProblem.OtherProgram, id, 0, string.Empty);
            }
        }

        return null;
    }

    /// <summary>Whether a waiting socket's address is this computer's own alone: 127.0.0.1 or ::1, as the server is started.</summary>
    public static bool IsOwnAddress(IPAddress address)
    {
        var plain = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        return plain.Equals(IPAddress.Loopback) || plain.Equals(IPAddress.IPv6Loopback);
    }

    /// <summary>Whether an address is this computer's loopback (127.0.0.0/8, ::1).</summary>
    public static bool IsLoopback(IPAddress address) =>
        IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address);

    private static bool IsUnspecified(IPAddress address) =>
        address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any);

    private static bool Same(string one, string other) =>
        string.Equals(Path.GetFullPath(one), Path.GetFullPath(other), StringComparison.OrdinalIgnoreCase);

    /// <summary>An address as said, an IPv4 address mapped into IPv6 as IPv4 (the tables hold no scope).</summary>
    private static string Said(IPAddress address) =>
        (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString();
}
