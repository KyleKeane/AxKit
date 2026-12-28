using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using AxDevMcp;
using AxKit.Core.Mcp;

namespace AxDevMcp.Tests;

/// <summary>
/// A long call keeps its client waiting (docs/axKit/dev-mcp.md DM-4.3, DM-10.2): pilot round one's hand_back ran 33
/// minutes, sent nothing, and the client ended it at 30. A call whose request carries a progress token is sent MCP's
/// progress notices while its script runs, with growing numbers and the script's newest line, and its answer whole and
/// last; a call without one is sent nothing extra; a cancel on the development server stops the running script with its process tree, and the
/// next request is answered. The server is driven over its streams (<see cref="DevServer.Serve"/>), its notices on
/// shorter intervals than the real ones; the scripts are stand-ins committed in a stand-in worktree (<see cref="StandIn"/>).
/// </summary>
[Trait("Holds", "shared-tool")]
public sealed class ProgressTests
{
    private const string Agent = "agent-standin";

    /// <summary>A stand-in for a long script: it prints a line, waits, prints another, waits, and ends.</summary>
    private const string Slow = """
        Write-Output 'first line'
        Start-Sleep -Milliseconds 1500
        Write-Output 'second line'
        Start-Sleep -Milliseconds 1500
        Write-Output 'last line'
        exit 0
        """;

    /// <summary>
    /// A stand-in for a script nobody waits for any more: it notes its own id and that of a program it starts (a tree,
    /// as test.ps1 starts dotnet), prints one line and waits two minutes.
    /// </summary>
    private const string Hanging = """
        [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'touches.pid.txt'), "$PID")
        $child = Start-Process -FilePath "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -ArgumentList '-NoProfile', '-Command', 'Start-Sleep -Seconds 120' -NoNewWindow -PassThru
        [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'touches.child.txt'), "$($child.Id)")
        Write-Output 'waiting'
        Start-Sleep -Seconds 120
        exit 0
        """;

    /// <summary>
    /// A stand-in for a coordinator server's script that writes (a bring, a commit, a push): it prints a line, waits,
    /// writes its marker file and ends, so that a test sees whether it ran to its end.
    /// </summary>
    private const string Writing = """
        Write-Output 'waiting'
        Start-Sleep -Milliseconds 2500
        [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'push.done.txt'), 'done')
        Write-Output 'done'
        exit 0
        """;

    private static readonly TimeSpan Within = TimeSpan.FromSeconds(30);

    /// <summary>The bound on a script's start, which only a hang reaches; the wait is for its first line.</summary>
    private static readonly TimeSpan Starting = TimeSpan.FromMinutes(3);

    /// <summary>A server of the stand-in (the development server unless named) whose notices come every second at most and a third of a second apart at least.</summary>
    private static DevServer Server(StandIn standIn, string kind = DevServer.Dev) =>
        new(kind, standIn.Path, Agent, null, standIn.LogFile)
        {
            NoticeEvery = TimeSpan.FromSeconds(1),
            LineNoticeAfter = TimeSpan.FromMilliseconds(300),
        };

    /// <summary>
    /// Sends call <paramref name="id"/> of touches with a token, its script the hanging stand-in, and waits for the notice
    /// that says its line; the ids of its process and of the program it started are added to <paramref name="ids"/>.
    /// </summary>
    private static void StartHanging(Wire wire, StandIn standIn, int id, List<int> ids)
    {
        wire.Send(WithToken(StandIn.CallLine(id, "touches", new JsonObject { ["changed"] = true }), id));
        var notice = wire.NextAfterStart();
        while (McpProtocol.Text(notice["params"]?["message"]) != "waiting")
        {
            Assert.Null(notice["id"]);
            notice = wire.Next(Within);
        }

        Assert.Equal(id, notice["params"]!["progressToken"]!.GetValue<int>());
        ids.Add(int.Parse(File.ReadAllText(Path.Combine(standIn.Path, "tools", "touches.pid.txt")), System.Globalization.CultureInfo.InvariantCulture));
        ids.Add(int.Parse(File.ReadAllText(Path.Combine(standIn.Path, "tools", "touches.child.txt")), System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>A tools/call line with a progress token in its params._meta, as a client that asks for progress writes it.</summary>
    private static string WithToken(string line, JsonNode token)
    {
        var request = JsonNode.Parse(line)!.AsObject();
        request["params"]!["_meta"] = new JsonObject { ["progressToken"] = token };
        return request.ToJsonString();
    }

    [Fact]
    public void A_call_with_a_progress_token_is_sent_notices_with_growing_numbers_and_the_scripts_lines_then_its_whole_answer_last()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree", new Dictionary<string, string> { ["tools/touches.ps1"] = Slow });
        using var wire = new Wire(Server(standIn));
        wire.Send(WithToken(StandIn.CallLine(7, "touches", new JsonObject { ["changed"] = true }), "touches-7"));

        var notices = new List<JsonObject>();
        JsonObject answer;
        var started = false;
        while (true)
        {
            // The first line waits for the script's start itself (a powershell on a script new to the computer, behind a
            // loaded runner's other work: GitHub's build of 2026-12-28 waited 30 seconds in vain); each next, for its own interval.
            var line = started ? wire.Next(Within) : wire.NextAfterStart();
            started = true;
            if (line["id"] is not null)
            {
                answer = line;
                break;
            }

            notices.Add(line);
        }

        Assert.True(notices.Count >= 2, $"{notices.Count} notice(s) while the script ran three seconds.");
        Assert.All(notices, notice => Assert.Equal("notifications/progress", McpProtocol.Text(notice["method"])));
        Assert.All(notices, notice => Assert.Equal("touches-7", McpProtocol.Text(notice["params"]!["progressToken"])));
        Assert.Equal(Enumerable.Range(1, notices.Count), notices.Select(notice => notice["params"]!["progress"]!.GetValue<int>()));
        var messages = notices.Select(notice => McpProtocol.Text(notice["params"]!["message"])).ToList();
        Assert.Contains("first line", messages);
        Assert.Contains("second line", messages);

        Assert.Equal(7, answer["id"]!.GetValue<int>());
        Assert.Equal(("first line\nsecond line\nlast line\nExit code: 0.", false), StandIn.Read(answer.ToJsonString()));
        Assert.Empty(wire.End());
    }

    [Fact]
    public void A_call_without_a_progress_token_is_sent_no_notice_and_only_its_answer()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree", new Dictionary<string, string> { ["tools/touches.ps1"] = Slow });
        using var wire = new Wire(Server(standIn));
        wire.Send(StandIn.CallLine(7, "touches", new JsonObject { ["changed"] = true }));

        var answer = wire.NextAfterStart();
        Assert.Null(answer["method"]);
        Assert.Equal(7, answer["id"]!.GetValue<int>());
        Assert.Equal(("first line\nsecond line\nlast line\nExit code: 0.", false), StandIn.Read(answer.ToJsonString()));
        Assert.Empty(wire.End());
    }

    [Fact]
    public void A_cancelled_calls_script_is_stopped_with_its_tree_it_is_not_answered_and_the_next_request_is()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree", new Dictionary<string, string> { ["tools/touches.ps1"] = Hanging });
        var ids = new List<int>();
        try
        {
            using var wire = new Wire(Server(standIn));

            // The script runs: a notice says its line, and a ping is answered while it runs, read beside it.
            StartHanging(wire, standIn, 5, ids);
            wire.Send("""{"jsonrpc":"2.0","id":6,"method":"ping"}""");
            Assert.Equal(6, wire.NextWithId(Within)["id"]!.GetValue<int>());

            // The client gives up on call 5 and asks for something else: the script is stopped and the next call answered.
            wire.Send("""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":5,"reason":"The client's time limit."}}""");
            wire.Send(StandIn.CallLine(8, "show", new JsonObject { ["spec"] = "AX-7.2" }));
            var next = wire.NextWithId(Within);
            Assert.Equal(8, next["id"]!.GetValue<int>());
            Assert.False(StandIn.Read(next.ToJsonString()).IsError);
            Assert.All(ids, id => Assert.True(Ended(id), $"The process {id} of the cancelled call still runs."));
            Assert.DoesNotContain(wire.End(), line => line["id"] is not null);
        }
        finally
        {
            foreach (var id in ids)
            {
                Stop(id);
            }
        }

        // The usage log counts the cancelled call as stopped, an error with the stopped exit code, and the next as run.
        var logged = File.ReadAllLines(standIn.LogFile).Select(line => JsonNode.Parse(line)!.AsObject()).ToList();
        Assert.Equal(["touches", "show"], logged.Select(line => McpProtocol.Text(line["tool"])));
        Assert.Equal(new int?[] { ScriptRun.StoppedExit, 0 }, logged.Select(line => line["exit"]?.GetValue<int>()));
        Assert.Equal([true, false], logged.Select(line => line["error"]!.GetValue<bool>()));
    }

    [Fact]
    public void A_request_cancelled_while_it_waits_its_turn_is_dropped_its_script_never_started_and_logged_as_dropped()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree", new Dictionary<string, string> { ["tools/touches.ps1"] = Hanging });
        var ids = new List<int>();
        try
        {
            using var wire = new Wire(Server(standIn));
            StartHanging(wire, standIn, 5, ids);

            // Call 9 waits behind call 5; the client cancels 9, then 5.
            wire.Send(StandIn.CallLine(9, "show", new JsonObject { ["spec"] = "AX-7.2" }));
            wire.Send("""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":9}}""");
            wire.Send("""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":5}}""");
            Assert.DoesNotContain(wire.End(), line => line["id"] is not null);
            Assert.All(ids, id => Assert.True(Ended(id), $"The process {id} of the cancelled call still runs."));
        }
        finally
        {
            foreach (var id in ids)
            {
                Stop(id);
            }
        }

        // Its usage line says it was dropped before its turn (DM-11.1), the stopped call's that it was cancelled.
        Assert.Empty(standIn.Words("tools/show.ps1"));
        var logged = File.ReadAllLines(standIn.LogFile).Select(line => JsonNode.Parse(line)!.AsObject()).ToList();
        Assert.Equal(["touches", "show"], logged.Select(line => McpProtocol.Text(line["tool"])));
        Assert.Equal([false, true], logged.Select(line => line["dropped"]!.GetValue<bool>()));
        Assert.Equal([true, false], logged.Select(line => line["cancelled"]!.GetValue<bool>()));
    }

    [Fact]
    public void On_the_coordinator_server_a_cancelled_call_is_not_answered_and_its_script_runs_to_its_end()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "main", new Dictionary<string, string> { ["tools/push-and-watch.ps1"] = Writing });
        var done = Path.Combine(standIn.Path, "tools", "push.done.txt");
        using var wire = new Wire(Server(standIn, DevServer.Coordinator));
        wire.Send(WithToken(StandIn.CallLine(5, "push", new JsonObject { ["minutes"] = 30 }), "push-5"));
        var notice = wire.NextAfterStart();
        while (McpProtocol.Text(notice["params"]?["message"]) != "waiting")
        {
            Assert.Null(notice["id"]);
            notice = wire.Next(Within);
        }

        // Cancelled halfway, the push is not stopped (a bring or a commit stopped there would leave the main checkout
        // half written): it ends and writes its marker, and the next call is answered after it, call 5 never.
        wire.Send("""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":5}}""");
        Assert.False(File.Exists(done), "The stand-in push ended before the cancel came.");
        wire.Send(StandIn.CallLine(6, "bring", new JsonObject { ["worktree"] = "agent-x", ["item"] = "the stand-in item" }));
        var next = wire.NextWithId(Within);
        Assert.Equal(6, next["id"]!.GetValue<int>());
        Assert.True(File.Exists(done), "The cancelled push was stopped before its end.");
        Assert.DoesNotContain(wire.End(), line => line["id"] is not null);

        // Its usage line is written as for any call that ran to its end.
        var logged = File.ReadAllLines(standIn.LogFile).Select(line => JsonNode.Parse(line)!.AsObject()).ToList();
        Assert.Equal(["push", "bring"], logged.Select(line => McpProtocol.Text(line["tool"])));
        Assert.Equal(new int?[] { 0, 0 }, logged.Select(line => line["exit"]?.GetValue<int>()));
    }

    [Fact]
    public void A_script_whose_call_is_cancelled_before_its_start_is_not_started()
    {
        using var standIn = new StandIn(SourceTexts.RepositoryRoot(), "worktree");
        var script = Path.Combine(standIn.Path, "tools", "show.ps1");
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        // A started script is waited for one step of 200 ms at least before a cancel stops it: one never started is back at once.
        var watch = Stopwatch.StartNew();
        var result = ScriptRun.Run(standIn.Path, script, ["-Spec", "AX-7.2"], null, cancelled.Token);
        Assert.True(watch.Elapsed < TimeSpan.FromMilliseconds(150), $"The cancelled call took {watch.ElapsedMilliseconds} ms: its script was started.");
        Assert.True(result.Stopped);
        Assert.Equal(ScriptRun.StoppedExit, result.ExitCode);
        Assert.Empty(standIn.Words("tools/show.ps1"));

        // Not cancelled, the same script runs.
        Assert.False(ScriptRun.Run(standIn.Path, script, ["-Spec", "AX-7.2"]).Stopped);
        Assert.Equal(["-Spec", "AX-7.2"], standIn.Words("tools/show.ps1"));
    }

    [Fact]
    public void A_notice_says_the_newest_line_cut_to_its_length_and_waits_its_intervals()
    {
        var sent = new List<string>();
        var notices = new ProgressNotices(JsonValue.Create("hand-back")!, "tools/hand-back.ps1", sent.Add, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(5));
        JsonNode Said(int index) => JsonNode.Parse(sent[index])!["params"]!;

        // A line, but under the five seconds since the start: nothing yet; at five, its notice.
        notices.Tick(TimeSpan.FromSeconds(4));
        notices.Line("touches: 3 classes to run");
        notices.Tick(TimeSpan.FromSeconds(4.9));
        Assert.Empty(sent);
        notices.Tick(TimeSpan.FromSeconds(5));
        Assert.Equal(("touches: 3 classes to run", 1), (McpProtocol.Text(Said(0)["message"]), Said(0)["progress"]!.GetValue<int>()));
        Assert.Equal("hand-back", McpProtocol.Text(Said(0)["progressToken"]));

        // A new line four seconds after: it waits its fifth; a blank line is no new line.
        notices.Line("test-1: ok");
        notices.Tick(TimeSpan.FromSeconds(9));
        Assert.Single(sent);
        notices.Tick(TimeSpan.FromSeconds(10));
        Assert.Equal(("test-1: ok", 2), (McpProtocol.Text(Said(1)["message"]), Said(1)["progress"]!.GetValue<int>()));
        notices.Line("   ");
        notices.Tick(TimeSpan.FromSeconds(39));
        Assert.Equal(2, sent.Count);

        // No new line for thirty seconds: the newest is said again, so that the client hears the call is alive.
        notices.Tick(TimeSpan.FromSeconds(40));
        Assert.Equal(("test-1: ok", 3), (McpProtocol.Text(Said(2)["message"]), Said(2)["progress"]!.GetValue<int>()));

        // A long line is cut to the notice's length, a tab made a space and a control character left out.
        notices.Line("\tcolour\u001b" + new string('x', 300));
        notices.Tick(TimeSpan.FromSeconds(45));
        var cut = McpProtocol.Text(Said(3)["message"])!;
        Assert.Equal(ProgressNotices.Length, cut.Length);
        Assert.StartsWith("colourxxx", cut, StringComparison.Ordinal);
        Assert.DoesNotContain("\u001b", cut, StringComparison.Ordinal);

        // A script that has written nothing by its thirtieth second is said to run.
        var quiet = new List<string>();
        var silent = new ProgressNotices(JsonValue.Create(9)!, "tools/hand-back.ps1", quiet.Add, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(5));
        silent.Tick(TimeSpan.FromSeconds(29));
        Assert.Empty(quiet);
        silent.Tick(TimeSpan.FromSeconds(30));
        Assert.Equal(ProgressNotices.NoLineYet("tools/hand-back.ps1"), McpProtocol.Text(JsonNode.Parse(Assert.Single(quiet))!["params"]!["message"]));

        // A request the client cancelled is sent no more notices, whatever its script writes.
        using var cancel = new CancellationTokenSource();
        var after = new List<string>();
        var dropped = new ProgressNotices(JsonValue.Create(10)!, "tools/push-and-watch.ps1", after.Add, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(5), cancel.Token);
        dropped.Line("pushed");
        dropped.Tick(TimeSpan.FromSeconds(6));
        Assert.Single(after);
        cancel.Cancel();
        dropped.Line("watching the build");
        dropped.Tick(TimeSpan.FromSeconds(60));
        Assert.Single(after);
    }

    /// <summary>Whether the process of <paramref name="id"/> has ended, waited for up to ten seconds.</summary>
    private static bool Ended(int id)
    {
        try
        {
            using var process = Process.GetProcessById(id);
            return process.WaitForExit(10_000);
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    /// <summary>Stops a process this test's stand-in started, by its id, when it still runs (a failing test leaves none behind).</summary>
    private static void Stop(int id)
    {
        try
        {
            using var process = Process.GetProcessById(id);
            process.Kill(entireProcessTree: true);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // It ended already.
        }
    }

    /// <summary>The server served over its two streams in a task of its own, as a client's pipes would carry the lines.</summary>
    private sealed class Wire : IDisposable
    {
        private readonly Feed _input = new();
        private readonly Heard _output = new();
        private readonly Task _serving;

        public Wire(DevServer server) => _serving = Task.Run(() => server.Serve(_input, _output));

        /// <summary>Writes a line on the server's input.</summary>
        public void Send(string line) => _input.Add(line);

        /// <summary>The next line the server wrote, as JSON, waited for up to <paramref name="within"/>.</summary>
        public JsonObject Next(TimeSpan within) =>
            _output.Take(within) is { } line ? JsonNode.Parse(line)!.AsObject() : throw new Xunit.Sdk.XunitException($"The server wrote no line in {within.TotalSeconds} seconds.");

        /// <summary>
        /// The first line of a call: waited for while the server serves, a second at a time, up to <see cref="Starting"/>
        /// (the event is the script's start and its first line; the server ending without one fails at once).
        /// </summary>
        public JsonObject NextAfterStart()
        {
            var clock = Stopwatch.StartNew();
            while (true)
            {
                if (_output.Take(TimeSpan.FromSeconds(1)) is { } line)
                {
                    return JsonNode.Parse(line)!.AsObject();
                }

                if (_serving.IsCompleted || clock.Elapsed > Starting)
                {
                    throw new Xunit.Sdk.XunitException($"The server wrote no line in {clock.Elapsed.TotalSeconds:0} seconds{(_serving.IsCompleted ? " and ended" : "")}.");
                }
            }
        }

        /// <summary>The next line the server wrote with an id (an answer), the notices before it passed over.</summary>
        public JsonObject NextWithId(TimeSpan within)
        {
            while (true)
            {
                var line = Next(within);
                if (line["id"] is not null)
                {
                    return line;
                }
            }
        }

        /// <summary>Ends the input, waits for the server to end and gives every line it wrote after those taken.</summary>
        public List<JsonObject> End()
        {
            _input.End();
            Assert.True(_serving.Wait(Within), "The server did not end when its input ended.");
            var rest = new List<JsonObject>();
            while (_output.Take(TimeSpan.Zero) is { } line)
            {
                rest.Add(JsonNode.Parse(line)!.AsObject());
            }

            return rest;
        }

        public void Dispose()
        {
            _input.End();
            _serving.Wait(Within);
            _input.Dispose();
            _output.Dispose();
        }
    }

    /// <summary>A server's input: the lines a test sends, read one by one until it ends.</summary>
    private sealed class Feed : TextReader
    {
        private readonly BlockingCollection<string> _lines = new();

        public void Add(string line) => _lines.Add(line);

        public void End()
        {
            if (!_lines.IsAddingCompleted)
            {
                _lines.CompleteAdding();
            }
        }

        public override string? ReadLine() => _lines.TryTake(out var line, Timeout.Infinite) ? line : null;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _lines.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>A server's output: each line it wrote, taken in order.</summary>
    private sealed class Heard : TextWriter
    {
        private readonly BlockingCollection<string> _lines = new();
        private readonly StringBuilder _partial = new();
        private volatile bool _disposed;

        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value)
        {
            // A server still writing after its test ended (a failed wait) writes into the void: an exception on its own
            // thread ended the whole test host once (GitHub's build of 2026-12-28), with every other test of the project.
            if (_disposed)
            {
                return;
            }

            if (value == '\n')
            {
                try
                {
                    _lines.Add(_partial.ToString());
                }
                catch (ObjectDisposedException)
                {
                    // Disposed between the look and the add.
                }

                _partial.Clear();
            }
            else
            {
                _partial.Append(value);
            }
        }

        public override void Write(string? value)
        {
            foreach (var character in value ?? "")
            {
                Write(character);
            }
        }

        public string? Take(TimeSpan within) => _lines.TryTake(out var line, within) ? line : null;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _disposed = true;
                _lines.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
