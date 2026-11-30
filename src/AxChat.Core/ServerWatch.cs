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

    /// <summary>A process of the server's job was not created from the program the user approved, by the native name Windows recorded at its creation (the third look at C3, H-b).</summary>
    OtherProgram,

    /// <summary>A program outside the job listens on the port the server was given, or nothing of the job does once the server has answered: what answered may not be the server.</summary>
    PortTaken,

    /// <summary>Windows did not give its tables of sockets, so nothing could be checked.</summary>
    Unreadable,

    /// <summary>Once it answered, the server answered a request without its key (asked once, at the start).</summary>
    TakesNoKey,

    /// <summary>Windows gave no full list of the processes of the server's job, or an empty one while the server ran (the second look at C3, M4).</summary>
    ProcessesUnreadable,

    /// <summary>Windows would not say which file a live process of the job runs, its access refused or the asking failed: one that hides its program is no process of the approved one (the second look at C3, H5; at once since the third, H-c).</summary>
    ProgramUnreadable,

    /// <summary>A check failed with an error, so nothing could be checked (the second look at C3, L5).</summary>
    CheckFailed,

    /// <summary>A library was added to the approved program's folder while the server ran, where its processes could load it (the third look at C3, H-d).</summary>
    LibraryAdded,

    /// <summary>A library held with the approved program is gone from its folder, which its hold should not allow.</summary>
    LibraryRemoved,
}

/// <summary>
/// One violation the watchdog found: its kind, the process, the port and the address where they belong to it; for a
/// socket that waits, whether it was TCP or UDP (<see cref="Protocol"/>); whether the check at the start found it,
/// before the key was sent (<see cref="AtStart"/>), or the watchdog afterwards. The words said to the user
/// (<see cref="Words"/>, <see cref="Said"/>) name the address, which is the user's own computer's, and say exactly what
/// was seen, no more; the words of the log (<see cref="LogWords"/>) are fixed words with numbers only (SPEC.md CH-7.4).
/// </summary>
public sealed record WatchViolation(WatchProblem Problem, int ProcessId, int Port, string Address)
{
    /// <summary>For <see cref="WatchProblem.WaitsOutside"/>: a TCP listener, or a UDP socket, which takes what is sent to it but takes no connection.</summary>
    public SocketProtocol Protocol { get; init; } = SocketProtocol.Tcp;

    /// <summary>Found by the check at the start, before the server was sent its key (the second look at C3, L6); else by the watchdog while it ran.</summary>
    public bool AtStart { get; init; }

    /// <summary>For <see cref="WatchProblem.LibraryAdded"/> and <see cref="WatchProblem.LibraryRemoved"/>: the library's name.</summary>
    public string File { get; init; } = string.Empty;

    /// <summary>What was wrong, after "llama.cpp's server was stopped: ".</summary>
    public string Words => Problem switch
    {
        WatchProblem.WaitsOutside when Protocol == SocketProtocol.Udp => $"one of its processes had a UDP socket on {Address}, port {Port}, {Where}; it may use 127.0.0.1 or ::1 alone",
        WatchProblem.WaitsOutside => $"one of its processes listened on {Address}, port {Port}, {Where}; it may listen on 127.0.0.1 or ::1 alone",
        WatchProblem.ConnectsOutside => $"one of its processes held a connection to {Address}, port {Port}, an address outside this computer's loopback",
        WatchProblem.ForeignClient => $"a program outside axChat, process {ProcessId}, connected to one of its model processes, port {Port}",
        WatchProblem.OtherProgram => $"process {ProcessId} of its job runs a file other than the llama-server you approved",
        WatchProblem.PortTaken when ProcessId != 0 => $"another program, process {ProcessId}, listens on its port {Port}{(AtStart ? "; its key was not sent to it" : string.Empty)}",
        WatchProblem.PortTaken => $"none of its processes listens on its port {Port}, so what answered there may be another program; its key was not sent to it",
        WatchProblem.TakesNoKey => $"it answered a request without its key on port {Port}, so any program on this computer could have used it; its key was not sent to it",
        WatchProblem.ProcessesUnreadable => "Windows gave no full list of the processes of its job while it ran, so they could not be checked",
        WatchProblem.ProgramUnreadable => $"Windows would not say which file process {ProcessId} of its job runs, so it could not be checked",
        WatchProblem.CheckFailed => "a check failed with an error, so it could not be checked",
        WatchProblem.LibraryAdded => $"a library, {File}, was added to the folder of the llama-server you approved, where its processes could load it",
        WatchProblem.LibraryRemoved => $"the library {File} is gone from the folder of the llama-server you approved",
        _ => "Windows did not give its tables of sockets, so it could not be checked",
    };

    /// <summary>The whole sentence said and written into the conversation: the stop, by the start's check or the watchdog, and why.</summary>
    public string Said => (AtStart ? "llama.cpp's server was stopped before its key was sent: " : "llama.cpp's server was stopped: ") + Words;

    /// <summary>Who stopped it, as Session, Safety says it: "the check at its start" or "the watchdog".</summary>
    public string StoppedBy => AtStart ? "the check at its start" : "the watchdog";

    /// <summary>The log's line: fixed words and numbers.</summary>
    public string LogWords => $"{Problem}, process {ProcessId}, port {Port}{(AtStart ? ", at the start" : string.Empty)}";

    /// <summary>Where a waiting socket was, in words: another address of the loopback, every address, or one other computers reach.</summary>
    private string Where =>
        !IPAddress.TryParse(Address, out var address) ? "an address other than 127.0.0.1 or ::1"
        : ServerWatch.IsLoopback(address) ? "an address other than 127.0.0.1 or ::1"
        : address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any) ? "every address of this computer, where other computers could reach it"
        : "where other computers could reach it";
}

/// <summary>
/// The watchdog's decision (docs/axChat/local-system.md section 6; SPEC.md CH-10.6), pure: from the rows of Windows'
/// socket tables (<see cref="SocketTable"/>) and the processes of the server's job, the first violation or none. A
/// process of the job waits (a TCP listener, a UDP socket) on 127.0.0.1 or ::1 alone, and holds a connection to this
/// computer's loopback alone; no process outside the job holds a connection to a port a model process listens on (only
/// the router talks to them; a second guard behind their key, the second look at C2, H2), nor listens on the server's
/// port; every process of the job was created from the approved program, by the native name Windows recorded
/// (<see cref="CheckPrograms"/>); the program's folder holds the libraries approved and no other
/// (<see cref="CheckLibraries"/>); the job's list of processes is there whole while the server runs
/// (<see cref="CheckList"/>). The rows of other processes are read only for the rules about the model processes and the
/// port. What it cannot see, since it looks every two seconds from outside: a connection that opens and closes between
/// two checks, a name looked up through Windows' own DNS service, a process started through Windows outside the job, a
/// library added and loaded between two checks; and code already running inside the server with the user's own rights
/// can defeat any check made by the same account. Only the operating system (a firewall rule or a sandbox, the
/// maintainer's decision) covers those.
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
                    return new WatchViolation(WatchProblem.WaitsOutside, row.ProcessId, row.LocalPort, Said(row.Local)) { Protocol = row.Protocol };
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
    /// The list of the job's processes (the second look at C3, M4): no list, or an empty one while the server has not
    /// ended (<paramref name="serverEnded"/>), is the violation <see cref="WatchProblem.ProcessesUnreadable"/>, never a
    /// server that has ended; null otherwise.
    /// </summary>
    public static WatchViolation? CheckList(IReadOnlyList<int>? ids, bool serverEnded) =>
        ids is null || (ids.Count == 0 && !serverEnded) ? new WatchViolation(WatchProblem.ProcessesUnreadable, 0, 0, string.Empty) : null;

    /// <summary>
    /// The files the processes of the job were created from, by the native name Windows recorded at each creation
    /// (<see cref="ProgramFile.ImageOf(int)"/>), never by opening a path again (the third look at C3, H-a, H-b): in the
    /// order of their ids, the first process whose name is neither the approved program's native path
    /// <paramref name="approved"/> nor Windows' console host's (<paramref name="consoleHost"/>, which Windows starts for a
    /// console program without a window) is <see cref="WatchProblem.OtherProgram"/>, a stream of the approved file and a
    /// link to it at another path among them (<see cref="ProgramFile.IsSameImage"/>); a live process whose name Windows
    /// will not say is <see cref="WatchProblem.ProgramUnreadable"/> at once (H-c); a process that has ended is passed
    /// over. Null when every process is the approved program or the console host.
    /// </summary>
    public static WatchViolation? CheckPrograms(IReadOnlyDictionary<int, ProcessImage> programs, string approved, string? consoleHost)
    {
        foreach (var (id, image) in programs.OrderBy(pair => pair.Key))
        {
            if (image.State == ImageState.Unreadable)
            {
                return new WatchViolation(WatchProblem.ProgramUnreadable, id, 0, string.Empty);
            }

            if (image.State == ImageState.Named && !ProgramFile.IsSameImage(image.Name, approved) && !(consoleHost is not null && ProgramFile.IsSameImage(image.Name, consoleHost)))
            {
                return new WatchViolation(WatchProblem.OtherProgram, id, 0, string.Empty);
            }
        }

        return null;
    }

    /// <summary>
    /// The libraries of the approved program's folder now (<paramref name="now"/>) against the ones held and approved
    /// (<paramref name="held"/>), by name in any case (the third look at C3, H-d): the first, by name, added is
    /// <see cref="WatchProblem.LibraryAdded"/>, else the first gone <see cref="WatchProblem.LibraryRemoved"/>; null when
    /// they are the same.
    /// </summary>
    public static WatchViolation? CheckLibraries(IReadOnlyList<string> now, IReadOnlySet<string> held)
    {
        if (now.Where(name => !held.Contains(name)).Order(StringComparer.OrdinalIgnoreCase).FirstOrDefault() is { } added)
        {
            return new WatchViolation(WatchProblem.LibraryAdded, 0, 0, string.Empty) { File = added };
        }

        var present = now.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return held.Where(name => !present.Contains(name)).Order(StringComparer.OrdinalIgnoreCase).FirstOrDefault() is { } gone
            ? new WatchViolation(WatchProblem.LibraryRemoved, 0, 0, string.Empty) { File = gone }
            : null;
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

    /// <summary>An address as said, an IPv4 address mapped into IPv6 as IPv4 (the tables hold no scope).</summary>
    private static string Said(IPAddress address) =>
        (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString();
}
