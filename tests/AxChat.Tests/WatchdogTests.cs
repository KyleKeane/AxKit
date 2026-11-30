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
/// another program, a library added to the program's folder; and the approval of the program and every library of its
/// folder by their names and SHA-256 (<see cref="ProgramApproval"/>).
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

    private const string Approved = @"\Device\HarddiskVolume3\llama\llama-server.exe";
    private const string Host = @"\Device\HarddiskVolume3\Windows\System32\conhost.exe";

    private static ProcessImage Named(string name) => new(ImageState.Named, name);

    [Fact]
    public void Every_process_of_the_job_was_created_from_the_approved_program_or_the_console_host_by_its_name()
    {
        // The third look at C3, H-a and H-b: by the native name Windows recorded at the creation, never by opening a
        // path again; any case, as Windows names files.
        var programs = new Dictionary<int, ProcessImage> { [100] = Named(Approved), [101] = Named(Approved.ToUpperInvariant()), [102] = Named(Host) };

        Assert.Null(ServerWatch.CheckPrograms(programs, Approved, Host));

        programs[104] = Named(@"\Device\HarddiskVolume3\llama\llama-server-copy.exe");
        Assert.Equal(new WatchViolation(WatchProblem.OtherProgram, 104, 0, string.Empty), ServerWatch.CheckPrograms(programs, Approved, Host));
        // A stream of the approved file has its identity, and is another program.
        programs[104] = Named(Approved + ":evil");
        Assert.Equal(WatchProblem.OtherProgram, ServerWatch.CheckPrograms(programs, Approved, Host)?.Problem);
        // Windows gave no console host's name: a process of that name is another program.
        programs.Remove(104);
        Assert.Equal(new WatchViolation(WatchProblem.OtherProgram, 102, 0, string.Empty), ServerWatch.CheckPrograms(programs, Approved, null));
    }

    [Fact]
    public void A_live_process_whose_file_Windows_will_not_say_is_a_violation_at_once_and_an_ended_one_none()
    {
        // The second look at C3, H5, and the third, H-c: a grace of one check kept by the process's id let a chain of
        // hiding processes, each a new id living across one check, pass every check (the reviewer's probe, "C chain:
        // ... flagged False"). Now an access refused is a violation at the first check; an ended process (error 87, or
        // a signalled handle) is passed over.
        var programs = new Dictionary<int, ProcessImage> { [100] = Named(Approved), [103] = ProcessImage.Unreadable };

        var violation = ServerWatch.CheckPrograms(programs, Approved, Host);

        Assert.Equal(new WatchViolation(WatchProblem.ProgramUnreadable, 103, 0, string.Empty), violation);
        Assert.Equal("Windows would not say which file process 103 of its job runs, so it could not be checked", violation!.Words);
        Assert.Null(ServerWatch.CheckPrograms(new Dictionary<int, ProcessImage> { [100] = Named(Approved), [103] = ProcessImage.Ended }, Approved, Host));
    }

    [Fact]
    public void A_library_added_to_the_programs_folder_or_gone_from_it_is_a_violation()
    {
        // The third look at C3, H-d.
        var held = new HashSet<string>(["ggml-base.dll", "llama.dll"], StringComparer.OrdinalIgnoreCase);

        Assert.Null(ServerWatch.CheckLibraries(["LLAMA.DLL", "ggml-base.dll"], held));

        var added = ServerWatch.CheckLibraries(["ggml-base.dll", "llama.dll", "ggml-cpu-zz.dll", "ggml-cpu-aa.dll"], held);
        Assert.Equal(new WatchViolation(WatchProblem.LibraryAdded, 0, 0, string.Empty) { File = "ggml-cpu-aa.dll" }, added);
        Assert.Equal("llama.cpp's server was stopped: a library, ggml-cpu-aa.dll, was added to the folder of the llama-server you approved, where its processes could load it", added!.Said);

        var gone = ServerWatch.CheckLibraries(["llama.dll"], held);
        Assert.Equal(new WatchViolation(WatchProblem.LibraryRemoved, 0, 0, string.Empty) { File = "ggml-base.dll" }, gone);
        Assert.Equal("the library ggml-base.dll is gone from the folder of the llama-server you approved", gone!.Words);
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

    private const string Other = "f0e1d2c3b4a5968778695a4b3c2d1e0ff0e1d2c3b4a5968778695a4b3c2d1e0f";

    private static readonly ServerFile[] Set =
        [new("llama-server.exe", Hash), new("llama.dll", Other), new("ggml-base.dll", Hash)];

    [Fact]
    public void The_set_is_approved_only_with_the_same_names_and_hashes_the_program_first()
    {
        // The third look at C3, H-d: the program and every library of its folder.
        Assert.Equal(ApprovalState.Approved, ProgramApproval.State(Set, Set));
        // The libraries in another order, a name in other capitals: the same set.
        Assert.Equal(ApprovalState.Approved, ProgramApproval.State(Set, [Set[0], new("GGML-BASE.DLL", Hash), Set[1]]));
        Assert.Equal(ApprovalState.Changed, ProgramApproval.State(Set, [Set[0], Set[1], new("ggml-base.dll", Other)]));
        Assert.Equal(ApprovalState.Changed, ProgramApproval.State(Set, [.. Set, new("ggml-cpu-x64.dll", Hash)]));
        Assert.Equal(ApprovalState.Changed, ProgramApproval.State(Set, Set[..2]));
        // The program is the first: a library's name and hash as the program is another set.
        Assert.Equal(ApprovalState.Changed, ProgramApproval.State(Set, [Set[2], Set[1], Set[0]]));
        Assert.Equal(ApprovalState.NotApproved, ProgramApproval.State([], Set));
        // Anything but a set as axChat writes it approves nothing: a hash in capitals, a name twice, a name with a folder.
        Assert.Equal(ApprovalState.NotApproved, ProgramApproval.State([new("llama-server.exe", Hash.ToUpperInvariant())], [new("llama-server.exe", Hash.ToUpperInvariant())]));
        Assert.False(ProgramApproval.IsSound([Set[0], Set[1], new("LLAMA.dll", Hash)]));
        Assert.False(ProgramApproval.IsSound([Set[0], new(@"..\llama.dll", Hash)]));
        Assert.False(ProgramApproval.IsSound([Set[0], new("llama.dll:x", Hash)]));
        Assert.Equal(64, ProgramApproval.Fingerprint(Set).Length);
        Assert.Equal(string.Empty, ProgramApproval.Fingerprint([]));
    }

    [Fact]
    public void The_question_names_what_changed_the_fingerprint_in_full_and_then_the_files()
    {
        ServerFile[] changedSet = [Set[0], new("llama.dll", Hash), Set[2], new("ggml-cpu-x64.dll", Other)];
        var changed = ProgramApproval.QuestionWords(ApprovalState.Changed, Set, changedSet);
        var first = ProgramApproval.QuestionWords(ApprovalState.NotApproved, [], Set);

        Assert.StartsWith($"llama-server.exe or a library in its folder has changed since you approved them: llama.dll changed; ggml-cpu-x64.dll added. Their fingerprint began {ProgramApproval.Short(ProgramApproval.Fingerprint(Set))} then and begins {ProgramApproval.Short(ProgramApproval.Fingerprint(changedSet))} now.", changed, StringComparison.Ordinal);
        Assert.StartsWith("axChat starts only a server program you approved, with every library in its folder, and llama-server.exe with its 2 libraries is not approved yet.", first, StringComparison.Ordinal);
        Assert.Contains("Their fingerprint, the SHA-256 of every file's name and SHA-256, is " + ProgramApproval.Fingerprint(Set) + ".", first, StringComparison.Ordinal);
        Assert.EndsWith("each with its SHA-256.\r\nllama-server.exe, SHA-256 " + Hash + "\r\nllama.dll, SHA-256 " + Other + "\r\nggml-base.dll, SHA-256 " + Hash, first, StringComparison.Ordinal);
        Assert.Equal("none", ProgramApproval.Short(string.Empty));
        Assert.Equal($"The server program llama-server.exe is approved with the 2 libraries in its folder: their fingerprint is {ProgramApproval.Fingerprint(Set)}", ProgramApproval.ApprovedWords(Set));
    }

    [Fact]
    public void The_change_is_said_by_name_and_many_names_in_short()
    {
        ServerFile[] many = [Set[0], .. Enumerable.Range(1, 8).Select(i => new ServerFile($"ggml-cpu-{i}.dll", Hash))];

        Assert.Equal("ggml-cpu-1.dll, ggml-cpu-2.dll, ggml-cpu-3.dll, ggml-cpu-4.dll, ggml-cpu-5.dll and 3 more added", ProgramApproval.ChangeWords([Set[0]], many));
        Assert.Equal("llama.dll, ggml-base.dll removed", ProgramApproval.ChangeWords(Set, [Set[0]]));
        Assert.Equal("llama-cli.exe added; llama-server.exe removed",ProgramApproval.ChangeWords([Set[0]], [new("llama-cli.exe", Hash)]));
    }

    [Fact]
    public void A_settings_file_keeps_a_sound_set_and_drops_anything_else()
    {
        using var temp = new TempFolder("axChat");
        var path = Path.Combine(temp.Path, "axChat.json");
        File.WriteAllText(path, "{\"serverProgram\": \"C:\\\\llama\\\\llama-server.exe\", \"serverFiles\": [{\"name\": \"llama-server.exe\", \"sha256\": \"" + Hash + "\"}, {\"name\": \"llama.dll\", \"sha256\": \"" + Other + "\"}]}");
        Assert.Equal([new ServerFile("llama-server.exe", Hash), new ServerFile("llama.dll", Other)], ChatSettings.Load(path, out _).ServerFiles);

        // The approval of earlier versions, the program's SHA-256 alone, approves nothing now: the first start asks.
        File.WriteAllText(path, "{\"serverProgramSha256\": \"" + Hash + "\"}");
        Assert.Empty(ChatSettings.Load(path, out _).ServerFiles);

        File.WriteAllText(path, "{\"serverFiles\": [{\"name\": \"llama-server.exe\", \"sha256\": \"not a hash\"}]}");
        Assert.Empty(ChatSettings.Load(path, out _).ServerFiles);
        File.WriteAllText(path, "{\"serverFiles\": [null]}");
        Assert.Empty(ChatSettings.Load(path, out _).ServerFiles);
    }
}
