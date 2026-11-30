using System.Net;
using System.Text;
using AxChat.Core;
using AxKit.TestShared;

namespace AxChat.Tests;

/// <summary>
/// The watchdog of the server axChat starts (SPEC.md CH-10.6; docs/axChat/local-system.md section 6): the reading of
/// Windows' socket tables from bytes Windows wrote (tests/fixtures/chat/sockets, its README), never the live table;
/// the decision (<see cref="ServerWatch"/>): a process of the job that waits on an address other than 127.0.0.1 or ::1,
/// holds a connection outside the loopback, a program outside the job connected to a model process, a process of
/// another program; and the approval of the program by its SHA-256 (<see cref="ProgramApproval"/>).
/// </summary>
public sealed class WatchdogTests
{
    /// <summary>The process of the capture.</summary>
    private const int Captured = 1064;

    private static byte[] Table(string name) => Fixtures.Bytes(Path.Combine("chat", "sockets", name));

    // ---- the tables ----

    [Fact]
    public void The_IPv4_TCP_table_gives_the_listener_both_ends_and_the_connection_being_made()
    {
        var rows = SocketTable.ReadTcp4(Table("tcp4.bin"));

        Assert.Equal(
            [
                new SocketRow(SocketProtocol.Tcp, IPAddress.Loopback, 57652, IPAddress.Any, 0, SocketTable.Listen, Captured),
                new SocketRow(SocketProtocol.Tcp, IPAddress.Loopback, 57652, IPAddress.Loopback, 57654, SocketTable.Established, Captured),
                new SocketRow(SocketProtocol.Tcp, IPAddress.Loopback, 57654, IPAddress.Loopback, 57652, SocketTable.Established, Captured),
                new SocketRow(SocketProtocol.Tcp, IPAddress.Parse("192.0.2.10"), 57656, IPAddress.Parse("192.0.2.10"), 9, SocketTable.SynSent, Captured),
            ],
            rows);
    }

    [Fact]
    public void The_IPv6_TCP_table_gives_the_listener_and_both_ends()
    {
        var rows = SocketTable.ReadTcp6(Table("tcp6.bin"));

        Assert.Equal(
            [
                new SocketRow(SocketProtocol.Tcp, IPAddress.IPv6Loopback, 57653, IPAddress.IPv6Any, 0, SocketTable.Listen, Captured),
                new SocketRow(SocketProtocol.Tcp, IPAddress.IPv6Loopback, 57653, IPAddress.IPv6Loopback, 57655, SocketTable.Established, Captured),
                new SocketRow(SocketProtocol.Tcp, IPAddress.IPv6Loopback, 57655, IPAddress.IPv6Loopback, 57653, SocketTable.Established, Captured),
            ],
            rows);
    }

    [Fact]
    public void The_UDP_tables_give_the_bound_sockets()
    {
        Assert.Equal([new SocketRow(SocketProtocol.Udp, IPAddress.Loopback, 54315, IPAddress.Any, 0, 0, Captured)], SocketTable.ReadUdp4(Table("udp4.bin")));
        Assert.Equal([new SocketRow(SocketProtocol.Udp, IPAddress.IPv6Loopback, 54316, IPAddress.IPv6Any, 0, 0, Captured)], SocketTable.ReadUdp6(Table("udp6.bin")));
    }

    [Fact]
    public void A_table_whose_count_runs_past_its_bytes_gives_the_rows_it_holds()
    {
        var bytes = Table("tcp4.bin");
        bytes[0] = 200;

        Assert.Equal(4, SocketTable.ReadTcp4(bytes).Count);
        Assert.Empty(SocketTable.ReadTcp4(bytes.AsSpan(0, 3)));
        Assert.Single(SocketTable.ReadTcp4(bytes.AsSpan(0, 4 + 24 + 10)));
    }

    // ---- the decision ----

    private static readonly IReadOnlySet<int> Job = new HashSet<int> { 100, 101 };

    private static SocketRow Listener(string address, int port, int id = 100) =>
        new(SocketProtocol.Tcp, IPAddress.Parse(address), port, IPAddress.Any, 0, SocketTable.Listen, id);

    private static SocketRow Connection(string local, int localPort, string remote, int remotePort, int id) =>
        new(SocketProtocol.Tcp, IPAddress.Parse(local), localPort, IPAddress.Parse(remote), remotePort, SocketTable.Established, id);

    [Fact]
    public void The_captured_table_of_loopback_sockets_alone_passes()
    {
        var job = new HashSet<int> { Captured };
        var rows = SocketTable.ReadTcp4(Table("tcp4.bin")).Take(3).Concat(SocketTable.ReadTcp6(Table("tcp6.bin")))
            .Concat(SocketTable.ReadUdp4(Table("udp4.bin"))).Concat(SocketTable.ReadUdp6(Table("udp6.bin"))).ToList();

        Assert.Null(ServerWatch.Check(rows, job, Captured, 57652));
        Assert.Null(ServerWatch.CheckServes(rows, job, 57652));
    }

    [Fact]
    public void The_captured_connection_to_another_address_is_a_violation()
    {
        var violation = ServerWatch.Check(SocketTable.ReadTcp4(Table("tcp4.bin")), new HashSet<int> { Captured }, Captured, 57652);

        Assert.Equal(new WatchViolation(WatchProblem.ConnectsOutside, Captured, 9, "192.0.2.10"), violation);
        Assert.Equal("one of its processes held a connection to 192.0.2.10, port 9, an address outside this computer's loopback", violation!.Words);
        Assert.Equal("ConnectsOutside, process 1064, port 9", violation.LogWords);
    }

    [Theory]
    [InlineData("0.0.0.0")]
    [InlineData("192.168.1.20")]
    [InlineData("::")]
    [InlineData("127.0.0.2")]
    public void A_listener_anywhere_but_127_0_0_1_or_1_is_a_violation(string address)
    {
        var violation = ServerWatch.Check([Listener("127.0.0.1", 50000), Listener(address, 50001, 101)], Job, 100, 50000);

        Assert.Equal(new WatchViolation(WatchProblem.WaitsOutside, 101, 50001, address), violation);
    }

    [Fact]
    public void A_UDP_socket_outside_the_loopback_is_a_violation()
    {
        var violation = ServerWatch.Check([new SocketRow(SocketProtocol.Udp, IPAddress.Any, 5353, IPAddress.Any, 0, 0, 101)], Job, 100, 50000);

        Assert.Equal(WatchProblem.WaitsOutside, violation?.Problem);
    }

    [Fact]
    public void Listeners_on_127_0_0_1_and_1_and_connections_between_them_pass()
    {
        SocketRow[] rows =
        [
            Listener("127.0.0.1", 50000),
            Listener("::1", 50000),
            Listener("127.0.0.1", 50001, 101),
            Connection("127.0.0.1", 50100, "127.0.0.1", 50001, 100),
            Connection("127.0.0.1", 50001, "127.0.0.1", 50100, 101),
            Connection("::ffff:127.0.0.1", 50101, "::ffff:127.0.0.1", 50000, 100),
        ];

        Assert.Null(ServerWatch.Check(rows, Job, 100, 50000));
    }

    [Fact]
    public void A_connection_out_of_the_computer_is_a_violation_even_while_it_is_being_made()
    {
        var made = new SocketRow(SocketProtocol.Tcp, IPAddress.Parse("10.0.0.5"), 50200, IPAddress.Parse("192.0.2.1"), 443, SocketTable.SynSent, 101);

        Assert.Equal(new WatchViolation(WatchProblem.ConnectsOutside, 101, 443, "192.0.2.1"), ServerWatch.Check([Listener("127.0.0.1", 50000), made], Job, 100, 50000));
    }

    [Fact]
    public void Sockets_of_other_programs_are_not_the_servers()
    {
        SocketRow[] rows = [Listener("0.0.0.0", 445, 4), Connection("10.0.0.5", 50300, "192.0.2.1", 443, 900), Listener("127.0.0.1", 50000)];

        Assert.Null(ServerWatch.Check(rows, Job, 100, 50000));
    }

    [Fact]
    public void A_program_outside_the_job_connected_to_a_model_process_is_a_violation()
    {
        SocketRow[] rows =
        [
            Listener("127.0.0.1", 50000),
            Listener("127.0.0.1", 50001, 101),
            Connection("127.0.0.1", 50400, "127.0.0.1", 50001, 777),
        ];

        var violation = ServerWatch.Check(rows, Job, 100, 50000);

        Assert.Equal(new WatchViolation(WatchProblem.ForeignClient, 777, 50001, "127.0.0.1"), violation);
        Assert.Equal("a program outside axChat, process 777, connected to one of its model processes, port 50001", violation!.Words);
    }

    [Fact]
    public void A_client_of_the_router_itself_or_a_connection_that_waits_out_its_time_is_not_a_foreign_client()
    {
        SocketRow[] rows =
        [
            Listener("127.0.0.1", 50000),
            Listener("127.0.0.1", 50001, 101),
            // axChat's own connection to the router, which takes the key.
            Connection("127.0.0.1", 50500, "127.0.0.1", 50000, 555),
            // A connection to a model process that has ended and is owned by no process.
            Connection("127.0.0.1", 50501, "127.0.0.1", 50001, 0),
        ];

        Assert.Null(ServerWatch.Check(rows, Job, 100, 50000));
    }

    private static readonly FileIdentity Approved = new(7, "0123456789ABCDEF0123456789ABCDEF");
    private static readonly FileIdentity Host = new(7, "00000000000000000000000000000042");
    private static readonly IReadOnlySet<int> NoneUnread = new HashSet<int>();

    [Fact]
    public void Every_process_of_the_job_runs_the_approved_file_or_the_console_host_by_its_identity()
    {
        // The second look at C3, H2: by the file's identity, never a path; a copy of the file is another file.
        var programs = new Dictionary<int, FileIdentity?> { [100] = Approved, [101] = Approved with { }, [102] = Host };

        Assert.Equal(((WatchViolation?)null, NoneUnread), Normalised(ServerWatch.CheckPrograms(programs, Approved, Host, NoneUnread)));

        programs[104] = Approved with { Id = "0123456789ABCDEF0123456789ABCDEE" };
        Assert.Equal(new WatchViolation(WatchProblem.OtherProgram, 104, 0, string.Empty), ServerWatch.CheckPrograms(programs, Approved, Host, NoneUnread).Violation);
        // The same id on another volume is another file.
        programs[104] = Approved with { Volume = 8 };
        Assert.Equal(WatchProblem.OtherProgram, ServerWatch.CheckPrograms(programs, Approved, Host, NoneUnread).Violation?.Problem);
    }

    [Fact]
    public void A_process_whose_file_Windows_will_not_say_is_a_violation_at_the_second_check_in_a_row()
    {
        // The second look at C3, H5: the job lists it, so it is alive; one check's grace for a process that ended
        // between the list and the asking.
        var programs = new Dictionary<int, FileIdentity?> { [100] = Approved, [103] = null };

        var first = ServerWatch.CheckPrograms(programs, Approved, Host, NoneUnread);
        Assert.Null(first.Violation);
        Assert.Equal(new[] { 103 }, first.Unread);

        var second = ServerWatch.CheckPrograms(programs, Approved, Host, first.Unread);
        Assert.Equal(new WatchViolation(WatchProblem.ProgramUnreadable, 103, 0, string.Empty), second.Violation);
        Assert.Equal("Windows would not say which file process 103 of its job runs, so it could not be checked", second.Violation!.Words);

        // One that is gone at the next check was no violation.
        Assert.Equal(((WatchViolation?)null, NoneUnread), Normalised(ServerWatch.CheckPrograms(new Dictionary<int, FileIdentity?> { [100] = Approved }, Approved, Host, first.Unread)));
    }

    [Fact]
    public void No_list_of_the_jobs_processes_or_an_empty_one_while_the_server_runs_is_a_violation()
    {
        // The second look at C3, M4.
        var violation = new WatchViolation(WatchProblem.ProcessesUnreadable, 0, 0, string.Empty);

        Assert.Equal(violation, ServerWatch.CheckList(null, serverEnded: false));
        Assert.Equal(violation, ServerWatch.CheckList(null, serverEnded: true));
        Assert.Equal(violation, ServerWatch.CheckList([], serverEnded: false));
        Assert.Null(ServerWatch.CheckList([], serverEnded: true));
        Assert.Null(ServerWatch.CheckList([100], serverEnded: false));
        Assert.Equal("Windows gave no full list of the processes of its job while it ran, so they could not be checked", violation.Words);
    }

    [Fact]
    public void Any_error_in_a_check_is_a_violation()
    {
        // The second look at C3, L5: never a silent pass, never an ended window.
        Assert.Equal(new WatchViolation(WatchProblem.CheckFailed, 0, 0, string.Empty), Watchdog.Guarded(() => throw new InvalidOperationException("planted")));
        Assert.Equal(new WatchViolation(WatchProblem.CheckFailed, 0, 0, string.Empty), Watchdog.Guarded(() => throw new UnauthorizedAccessException()));
        Assert.Null(Watchdog.Guarded(() => null));
    }

    private static (WatchViolation?, IReadOnlySet<int>) Normalised((WatchViolation? Violation, IReadOnlySet<int> Unread) result) =>
        (result.Violation, result.Unread.Count == 0 ? NoneUnread : result.Unread);

    [Fact]
    public void Another_program_on_the_servers_port_is_a_violation()
    {
        // The second look at C2, M3: what listens on the port the server was given is the server's job alone.
        SocketRow[] rows = [Listener("0.0.0.0", 50000, 666), Listener("127.0.0.1", 50001, 101)];

        var violation = ServerWatch.Check(rows, Job, 100, 50000);

        Assert.Equal(new WatchViolation(WatchProblem.PortTaken, 666, 50000, "0.0.0.0"), violation);
        // The second look at C3, M3: at a tick the key has gone to the server already, and nothing is claimed of it;
        // at the check of the start it has not.
        Assert.Equal("another program, process 666, listens on its port 50000", violation!.Words);
        Assert.Equal("another program, process 666, listens on its port 50000; its key was not sent to it", (violation with { AtStart = true }).Words);
        // The same port on another computer's address is no taking of it; a time-out row (process 0) neither.
        Assert.Null(ServerWatch.Check([Listener("127.0.0.1", 50000), new SocketRow(SocketProtocol.Tcp, IPAddress.Loopback, 50000, IPAddress.Any, 0, SocketTable.Listen, 0)], Job, 100, 50000));
    }

    [Fact]
    public void Once_it_answered_the_server_listens_on_its_port_or_nothing_is_sent()
    {
        Assert.Null(ServerWatch.CheckServes([Listener("127.0.0.1", 50000)], Job, 50000));

        var violation = ServerWatch.CheckServes([Listener("127.0.0.1", 50001, 101)], Job, 50000);

        Assert.Equal(new WatchViolation(WatchProblem.PortTaken, 0, 50000, "127.0.0.1"), violation);
        Assert.Equal("none of its processes listens on its port 50000, so what answered there may be another program; its key was not sent to it", violation!.Words);
    }

    [Fact]
    public void Nothing_read_is_said_as_nothing_checked()
    {
        var violation = new WatchViolation(WatchProblem.Unreadable, 0, 0, string.Empty);

        Assert.Equal("Windows did not give its tables of sockets, so it could not be checked", violation.Words);
    }

    [Fact]
    public void A_listener_is_said_by_where_it_was_and_a_UDP_socket_as_a_socket()
    {
        // The second look at C3, M3: 127.0.0.2 is no address other computers reach; UDP takes no connections.
        Assert.Equal("one of its processes listened on 127.0.0.2, port 50001, an address other than 127.0.0.1 or ::1; it may listen on 127.0.0.1 or ::1 alone",
            ServerWatch.Check([Listener("127.0.0.2", 50001, 101)], Job, 100, 50000)!.Words);
        Assert.Equal("one of its processes listened on 0.0.0.0, port 50001, every address of this computer, where other computers could reach it; it may listen on 127.0.0.1 or ::1 alone",
            ServerWatch.Check([Listener("0.0.0.0", 50001, 101)], Job, 100, 50000)!.Words);
        Assert.Equal("one of its processes listened on 192.168.1.20, port 50001, where other computers could reach it; it may listen on 127.0.0.1 or ::1 alone",
            ServerWatch.Check([Listener("192.168.1.20", 50001, 101)], Job, 100, 50000)!.Words);
        Assert.Equal("one of its processes had a UDP socket on 0.0.0.0, port 5353, every address of this computer, where other computers could reach it; it may use 127.0.0.1 or ::1 alone",
            ServerWatch.Check([new SocketRow(SocketProtocol.Udp, IPAddress.Any, 5353, IPAddress.Any, 0, 0, 101)], Job, 100, 50000)!.Words);
    }

    [Fact]
    public void A_stop_by_the_start_check_is_said_as_the_starts_and_one_by_the_watchdog_as_the_watchdogs()
    {
        // The second look at C3, L6: Session, Safety and the log tell them apart.
        var tick = new WatchViolation(WatchProblem.ConnectsOutside, 101, 9, "192.0.2.10");
        var start = new WatchViolation(WatchProblem.TakesNoKey, 100, 50000, "127.0.0.1") { AtStart = true };

        Assert.Equal("llama.cpp's server was stopped: one of its processes held a connection to 192.0.2.10, port 9, an address outside this computer's loopback", tick.Said);
        Assert.Equal("llama.cpp's server was stopped before its key was sent: it answered a request without its key on port 50000, so any program on this computer could have used it; its key was not sent to it", start.Said);
        Assert.Equal(("the watchdog", "the check at its start"), (tick.StoppedBy, start.StoppedBy));
        Assert.Equal("TakesNoKey, process 100, port 50000, at the start", start.LogWords);
    }

    [Fact]
    public void No_word_of_the_watchdog_claims_more_than_it_checks()
    {
        // The second look at C3, M2 and M3: no "connected to nothing" (it sees its checks, not between them), no
        // "nothing was sent" (at a tick the key has gone; what was not sent is the key, at the start). The class:
        // every violation's words, the watchdog's state and every text and document of axChat's.
        string[] claims = ["connected to nothing", "connect to nothing", "connects to nothing", "nothing was sent"];
        var words = Enum.GetValues<WatchProblem>()
            .SelectMany(problem => new[] { 0, 7 }.Select(id => new WatchViolation(problem, id, 50000, "127.0.0.2")))
            .SelectMany(violation => new[] { violation, violation with { AtStart = true }, violation with { Protocol = SocketProtocol.Udp } })
            .SelectMany(violation => new[] { violation.Words, violation.Said })
            .Append(Watchdog.WatchingWords(12, 1, 2))
            .ToList();
        var root = SourceTexts.RepositoryRoot();
        var files = new[] { Path.Combine("src", "AxChat"), Path.Combine("src", "AxChat.Core"), Path.Combine("docs", "axChat"), Path.Combine("tests", "scripts", "axChat") }
            .SelectMany(folder => Directory.GetFiles(Path.Combine(root, folder), "*.*", SearchOption.AllDirectories))
            .Where(file => file.EndsWith(".cs", StringComparison.Ordinal) || file.EndsWith(".md", StringComparison.Ordinal) || file.EndsWith(".txt", StringComparison.Ordinal) || file.EndsWith(".json", StringComparison.Ordinal))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .Concat([Path.Combine(root, "PRIVACY.md"), Path.Combine(root, "SECURITY.md")])
            .ToList();

        var found = words.Where(text => claims.Any(claim => text.Contains(claim, StringComparison.OrdinalIgnoreCase)))
            .Concat(files.Where(file => claims.Any(claim => File.ReadAllText(file).Contains(claim, StringComparison.OrdinalIgnoreCase))).Select(file => Path.GetRelativePath(root, file)))
            .ToList();

        Assert.True(found.Count == 0, "Words that claim more than the watchdog checks:\n" + string.Join("\n", found));
    }

    // ---- the approval ----

    private const string Hash = "1a2b3c4d5e6f708192a3b4c5d6e7f8091a2b3c4d5e6f708192a3b4c5d6e7f809";

    [Fact]
    public void The_hash_is_the_SHA_256_of_the_file_in_small_letters()
    {
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes("abc"));

        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", ProgramApproval.Of(stream));
    }

    [Fact]
    public void The_program_is_approved_only_with_the_same_hash()
    {
        Assert.Equal(ApprovalState.Approved, ProgramApproval.State(Hash, Hash));
        Assert.Equal(ApprovalState.Changed, ProgramApproval.State(Hash, "f" + Hash[1..]));
        Assert.Equal(ApprovalState.NotApproved, ProgramApproval.State(string.Empty, Hash));
        // Anything but a hash as axChat writes it approves nothing, a hash in capitals among them.
        Assert.Equal(ApprovalState.NotApproved, ProgramApproval.State(Hash.ToUpperInvariant(), Hash.ToUpperInvariant()));
    }

    [Fact]
    public void The_question_names_the_change_and_the_hash_in_full()
    {
        var changed = ProgramApproval.QuestionWords(ApprovalState.Changed, "llama-server.exe", "f" + Hash[1..], Hash);
        var first = ProgramApproval.QuestionWords(ApprovalState.NotApproved, "llama-server.exe", string.Empty, Hash);

        Assert.StartsWith("llama-server.exe has changed since you approved it: its SHA-256 began fa2b 3c4d then and begins 1a2b 3c4d now.", changed, StringComparison.Ordinal);
        Assert.StartsWith("axChat starts only a server program you approved, and llama-server.exe is not approved yet.", first, StringComparison.Ordinal);
        Assert.All([changed, first], words => Assert.Contains("Its SHA-256 is " + Hash + ".", words, StringComparison.Ordinal));
        Assert.Equal("none", ProgramApproval.Short(string.Empty));
    }

    [Fact]
    public void A_settings_file_keeps_a_hash_and_drops_anything_else()
    {
        using var temp = new TempFolder("axChat");
        var path = Path.Combine(temp.Path, "axChat.json");
        File.WriteAllText(path, "{\"serverProgram\": \"C:\\\\llama\\\\llama-server.exe\", \"serverProgramSha256\": \"" + Hash + "\"}");
        Assert.Equal(Hash, ChatSettings.Load(path, out _).ServerProgramSha256);

        File.WriteAllText(path, "{\"serverProgramSha256\": \"not a hash\"}");
        Assert.Equal(string.Empty, ChatSettings.Load(path, out _).ServerProgramSha256);
    }
}
