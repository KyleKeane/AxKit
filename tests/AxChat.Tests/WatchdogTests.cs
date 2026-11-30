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

    [Fact]
    public void Every_process_of_the_job_runs_the_approved_program_or_the_console_host()
    {
        const string approved = @"C:\llama\llama-server.exe";
        const string host = @"C:\Windows\System32\conhost.exe";
        var programs = new Dictionary<int, string?> { [100] = approved, [101] = @"c:\LLAMA\llama-server.exe", [102] = host, [103] = null };

        Assert.Null(ServerWatch.CheckPrograms(programs, approved, host));

        programs[104] = @"C:\Windows\System32\cmd.exe";
        Assert.Equal(new WatchViolation(WatchProblem.OtherProgram, 104, 0, string.Empty), ServerWatch.CheckPrograms(programs, approved, host));
    }

    [Fact]
    public void Another_program_on_the_servers_port_is_a_violation()
    {
        // The second look at C2, M3: what listens on the port the server was given is the server's job alone.
        SocketRow[] rows = [Listener("0.0.0.0", 50000, 666), Listener("127.0.0.1", 50001, 101)];

        var violation = ServerWatch.Check(rows, Job, 100, 50000);

        Assert.Equal(new WatchViolation(WatchProblem.PortTaken, 666, 50000, "0.0.0.0"), violation);
        Assert.Equal("another program, process 666, listens on its port 50000; nothing was sent to it", violation!.Words);
        // The same port on another computer's address is no taking of it; a time-out row (process 0) neither.
        Assert.Null(ServerWatch.Check([Listener("127.0.0.1", 50000), new SocketRow(SocketProtocol.Tcp, IPAddress.Loopback, 50000, IPAddress.Any, 0, SocketTable.Listen, 0)], Job, 100, 50000));
    }

    [Fact]
    public void Once_it_answered_the_server_listens_on_its_port_or_nothing_is_sent()
    {
        Assert.Null(ServerWatch.CheckServes([Listener("127.0.0.1", 50000)], Job, 50000));

        var violation = ServerWatch.CheckServes([Listener("127.0.0.1", 50001, 101)], Job, 50000);

        Assert.Equal(new WatchViolation(WatchProblem.PortTaken, 0, 50000, "127.0.0.1"), violation);
        Assert.Equal("none of its processes listens on its port 50000, so what answered there may be another program; nothing was sent to it", violation!.Words);
    }

    [Fact]
    public void Nothing_read_is_said_as_nothing_checked()
    {
        var violation = new WatchViolation(WatchProblem.Unreadable, 0, 0, string.Empty);

        Assert.Equal("Windows did not give its table of connections, so the watchdog could not check it", violation.Words);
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
