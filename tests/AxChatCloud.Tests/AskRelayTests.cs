using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using AxChatCloud.Core.Hooks;
using AxChatCloud.Core.Streaming;

namespace AxChatCloud.Tests;

/// <summary>
/// The relay of a Claude Code's questions (docs/axChatCloud/stream-mode.md SM-7.3), with stand-ins on both of its
/// sides: Claude Code's requests as lines, and the window as a function or as the other end of a pipe. What it must
/// hold: a question goes to the window as it came and the answer back as it came; anything that is no answer, and
/// every way the window cannot be asked, is answered with no.
/// </summary>
public sealed class AskRelayTests
{
    private const string Question = """{"tool_name":"Write","input":{"file_path":"a.txt","content":"hi"},"tool_use_id":"toolu_1"}""";


    /// <summary>What the relay writes for the requests given, one line a request, with the window as a function.</summary>
    private static List<JsonElement> Served(Func<byte[], byte[]?> ask, params string[] requests)
    {
        var output = new StringWriter { NewLine = "\n" };
        AskRelay.Serve(new StringReader(string.Join("\n", requests)), output, ask);
        return output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => JsonDocument.Parse(line).RootElement.Clone()).ToList();
    }

    private static string Call(int id, string arguments) =>
        "{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"method\":\"tools/call\",\"params\":{\"name\":\"approve\",\"arguments\":" + arguments + "}}";

    /// <summary>The text of a call's answer: what the tool gave back.</summary>
    private static string Text(JsonElement answer) => answer.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!;

    [Fact]
    public void It_says_what_it_is_and_names_its_one_tool()
    {
        var answers = Served(
            _ => null,
            """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{}}}""",
            """{"jsonrpc":"2.0","method":"notifications/initialized"}""",
            """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""",
            """{"jsonrpc":"2.0","id":3,"method":"resources/list"}""",
            "not a request at all");

        // One answer for each request with an id: the notification and the line that is no request get none.
        Assert.Equal([1, 2, 3], answers.Select(answer => answer.GetProperty("id").GetInt32()));
        Assert.Equal("2025-06-18", answers[0].GetProperty("result").GetProperty("protocolVersion").GetString());
        Assert.Equal(AskRelay.Server, answers[0].GetProperty("result").GetProperty("serverInfo").GetProperty("name").GetString());
        var tool = Assert.Single(answers[1].GetProperty("result").GetProperty("tools").EnumerateArray());
        Assert.Equal(AskRelay.Tool, tool.GetProperty("name").GetString());
        Assert.Equal("mcp__axask__approve", AskRelay.ToolName);
        Assert.Equal(JsonValueKind.Object, answers[2].GetProperty("result").ValueKind);
    }

    [Fact]
    public void A_question_goes_to_the_window_as_it_came_and_the_answer_back_as_it_came()
    {
        byte[]? asked = null;
        var allow = ClaudeCodeStream.AllowAnswer(JsonDocument.Parse("""{"file_path":"a.txt","content":"hi"}""").RootElement);
        var answers = Served(
            question =>
            {
                asked = question;
                return Encoding.UTF8.GetBytes(allow);
            },
            Call(7, Question));

        Assert.Equal(Question, Encoding.UTF8.GetString(asked!));
        Assert.Equal(7, answers[0].GetProperty("id").GetInt32());
        Assert.Equal(allow, Text(answers[0]));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("yes")]
    [InlineData("{\"behavior\":\"maybe\"}")]
    [InlineData("{\"allowed\":true}")]
    [InlineData("[\"allow\"]")]
    public void What_is_no_answer_is_answered_with_no(string? fromTheWindow)
    {
        var answers = Served(_ => fromTheWindow is null ? null : Encoding.UTF8.GetBytes(fromTheWindow), Call(1, Question));

        using var answer = JsonDocument.Parse(Text(answers[0]));
        Assert.Equal("deny", answer.RootElement.GetProperty("behavior").GetString());
        Assert.Equal(AskRelay.NoWindowWords, answer.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public void A_window_that_throws_and_a_call_without_a_question_are_answered_with_no()
    {
        var thrown = Served(_ => throw new IOException("the pipe broke"), Call(1, Question));
        Assert.Contains("\"deny\"", Text(thrown[0]));

        var asked = false;
        var without = Served(
            _ =>
            {
                asked = true;
                return null;
            },
            """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"approve"}}""");
        Assert.Contains("\"deny\"", Text(without[0]));
        Assert.False(asked);
    }

    [Theory]
    [InlineData("{\"behavior\":\"allow\",\"updatedInput\":{}}", true)]
    [InlineData("{\"behavior\":\"deny\",\"message\":\"no\"}", true)]
    [InlineData("{\"behavior\":\"ask\"}", false)]
    [InlineData("{\"behavior\":true}", false)]
    [InlineData("{}", false)]
    [InlineData("allow", false)]
    public void An_answer_is_an_object_whose_behaviour_is_allow_or_deny(string text, bool isAnswer)
    {
        Assert.Equal(isAnswer, AskRelay.IsAnswer(text));
    }

    [Fact]
    public void The_question_is_one_frame_and_the_answers_frame_is_read()
    {
        var answer = Encoding.UTF8.GetBytes("""{"behavior":"deny","message":"no"}""");
        var fromWindow = new MemoryStream();
        HookFrame.Write(fromWindow, answer);
        fromWindow.Position = 0;
        var pipe = new TwoWay(fromWindow);
        string? connectedTo = null;
        PipeServer? heldTo = null;

        var back = AskRelay.Ask(
            Encoding.UTF8.GetBytes(Question),
            AskRelay.PipePrefix + "1234-5678-S-1-5-21-0f",
            (name, server, _) =>
            {
                connectedTo = name;
                heldTo = server;
                return pipe;
            });

        Assert.Equal(answer, back);
        // The whole name is connected to, and the pipe is held to the process the name carries.
        Assert.Equal(AskRelay.PipePrefix + "1234-5678-S-1-5-21-0f", connectedTo);
        Assert.Equal(new PipeServer(1234, 5678), heldTo);
        Assert.Equal(Encoding.UTF8.GetByteCount(Question) + "\n" + Question, Encoding.UTF8.GetString(pipe.Written.ToArray()));
    }

    [Fact]
    public void A_window_that_cannot_be_asked_gives_nothing_and_never_an_exception()
    {
        var question = Encoding.UTF8.GetBytes(Question);
        var connected = false;
        Stream? Never(string name, PipeServer server, int ms)
        {
            connected = true;
            return null;
        }

        // No variable, a variable of another pipe (the hooks' prefix), a path in the name: nothing is connected to.
        Assert.Null(AskRelay.Ask(question, null, Never));
        Assert.Null(AskRelay.Ask(question, OtherPipePrefix + "1234-5678-S-1-5-21-0f", Never));
        Assert.Null(AskRelay.Ask(question, AskRelay.PipePrefix + @"1234-5678-..\other", Never));
        // The value's earlier form, a name and a secret after a semicolon, names no pipe.
        Assert.Null(AskRelay.Ask(question, AskRelay.PipePrefix + "1234-5678-S-1;" + new string('a', 64), Never));
        Assert.False(connected);

        var variable = AskRelay.PipePrefix + "1234-5678-S-1-5-21-0f";
        // The window is not there or its pipe is not this user's own (no pipe is given), the connection throws,
        // the answer is no frame, the pipe ends early.
        Assert.Null(AskRelay.Ask(question, variable, (_, _, _) => null));
        Assert.Null(AskRelay.Ask(question, variable, (_, _, _) => throw new TimeoutException()));
        Assert.Null(AskRelay.Ask(question, variable, (_, _, _) => new TwoWay(new MemoryStream("no frame\n{}"u8.ToArray()))));
        Assert.Null(AskRelay.Ask(question, variable, (_, _, _) => new TwoWay(new MemoryStream())));
    }

    /// <summary>
    /// A name that carries no process (an id and a creation time) the relay can hold the pipe to: no pipe is connected
    /// to, and Claude Code is answered no as for a window that could not be reached. In order: the names' forms
    /// without the process (the SID right after the prefix) and with the id alone; for the id, then for the creation
    /// time: no number, zero, a leading zero, a sign, too many digits, past the largest, nothing after it.
    /// </summary>
    [Theory]
    [InlineData("S-1-5-21-0f-0123456789abcdef")]
    [InlineData("1234-S-1-5-21-0f-0123456789abcdef")]
    [InlineData("x12-5678-S-1-5-21-0f")]
    [InlineData("0-5678-S-1-5-21-0f")]
    [InlineData("0012-5678-S-1-5-21-0f")]
    [InlineData("-12-5678-S-1-5-21-0f")]
    [InlineData("12345678901-5678-S-1-5-21-0f")]
    [InlineData("4294967296-5678-S-1-5-21-0f")]
    [InlineData("1234")]
    [InlineData("1234-")]
    [InlineData("1234-x5678-S-1-5-21-0f")]
    [InlineData("1234-0-S-1-5-21-0f")]
    [InlineData("1234-05678-S-1-5-21-0f")]
    [InlineData("1234--5678-S-1-5-21-0f")]
    [InlineData("1234-12345678901234567890-S-1-5-21-0f")]
    [InlineData("1234-9223372036854775808-S-1-5-21-0f")]
    [InlineData("1234-5678")]
    [InlineData("1234-5678-")]
    public void A_name_without_the_servers_process_reaches_no_pipe_and_is_answered_no(string afterThePrefix)
    {
        var connected = false;
        var answers = Served(
            question => AskRelay.Ask(question, AskRelay.PipePrefix + afterThePrefix, (_, _, _) =>
            {
                connected = true;
                return null;
            }),
            Call(1, Question));

        Assert.False(connected);
        using var answer = JsonDocument.Parse(Text(answers[0]));
        Assert.Equal("deny", answer.RootElement.GetProperty("behavior").GetString());
        Assert.Equal(AskRelay.NoWindowWords, answer.RootElement.GetProperty("message").GetString());
    }

    /// <summary>The longest wait of a step that happens at once on a busy computer; a step that works ends it.</summary>
    private const int AtOnceMs = 30_000;

    /// <summary>The error of a pipe whose client connected and left before the wait for it began (ERROR_NO_DATA).</summary>
    private const int ClosingBeforeTheWait = unchecked((int)0x800700E8);

    /// <summary>The test process as Windows names it exactly: its id and its creation time.</summary>
    private static PipeServer ThisProcess() =>
        new((uint)Environment.ProcessId, AskRelay.CreatedAt((uint)Environment.ProcessId) ?? throw new InvalidOperationException("No creation time"));

    /// <summary>
    /// A pipe of the right name, owned by this user at Medium integrity, served by another process than the one its
    /// name carries, as a program of this account makes it in the pause after a fault of the window's pipe: the relay
    /// writes nothing to it and Claude Code is answered no. Staged with the test process as that program and the name
    /// carrying the id of the System process (4), which is always running and is never the test.
    /// </summary>
    [Fact]
    public void A_pipe_another_process_serves_under_the_windows_name_is_sent_nothing_and_answered_no()
    {
        const uint otherProcess = 4;
        Assert.NotEqual(otherProcess, (uint)Environment.ProcessId);
        SentNothingAndAnsweredNo(new PipeServer(otherProcess, ThisProcess().Created));
    }

    /// <summary>
    /// A pipe served by a process with the window's id but created at another time, as a process that was given the
    /// id of a window that has ended, while a relay of that window outlives it: the relay writes nothing to it and
    /// Claude Code is answered no. Staged with the test process serving, the name carrying its own id and a creation
    /// time one step (100 ns) after its own.
    /// </summary>
    [Fact]
    public void A_pipe_served_under_the_windows_id_by_a_process_created_at_another_time_is_sent_nothing_and_answered_no()
    {
        var self = ThisProcess();
        SentNothingAndAnsweredNo(self with { Created = self.Created + 1 });
    }

    /// <summary>The test process serves a pipe named for <paramref name="named"/>, and the relay's question to it is read: no byte reaches it, and the answer is no.</summary>
    private static void SentNothingAndAnsweredNo(PipeServer named)
    {
        var name = HookFrame.NewPipeName(AskRelay.PipePrefix, named, AxKit.Core.UserPipe.User().Value);
        using var server = NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0, AxKit.Core.UserPipe.Security());
        var seen = -1;
        var squatter = new Thread(() =>
        {
            try
            {
                server.WaitForConnection();
                // The first read: 0 when the relay closed its end with nothing written, else what it wrote.
                seen = server.Read(new byte[4096], 0, 4096);
            }
            catch (IOException ex) when (ex.HResult == ClosingBeforeTheWait)
            {
                // The relay connected and closed its end before this wait began: nothing was written.
                seen = 0;
            }

            // A relay that wrote waits for an answer: closing the pipe ends its wait.
            server.Dispose();
        })
        {
            IsBackground = true,
        };
        squatter.Start();

        var answers = Served(question => AskRelay.Ask(question, name, (pipe, held, _) => AskRelay.Connect(pipe, held, AtOnceMs)), Call(1, Question));

        Assert.True(squatter.Join(AtOnceMs), "The relay never connected to the pipe");
        Assert.Equal(0, seen);
        using var answer = JsonDocument.Parse(Text(answers[0]));
        Assert.Equal("deny", answer.RootElement.GetProperty("behavior").GetString());
        Assert.Equal(AskRelay.NoWindowWords, answer.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public void Over_a_real_pipe_the_window_reads_the_question_and_its_answer_comes_back()
    {
        var name = AskRelay.NewPipeName("S-1-5-21-tests");
        var answer = Encoding.UTF8.GetBytes("""{"behavior":"allow","updatedInput":{"file_path":"a.txt","content":"hi"}}""");
        byte[]? read = null;
        // The pipe as the window makes it: this user its owner, which the relay asks before it writes (UserPipe.Connect).
        using var server = NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0, AxKit.Core.UserPipe.Security());
        var window = new Thread(() =>
        {
            server.WaitForConnection();
            read = HookFrame.Read(server, out _);
            HookFrame.Write(server, answer);
            server.WaitForPipeDrain();
        })
        {
            IsBackground = true,
        };
        window.Start();

        var back = AskRelay.Ask(Encoding.UTF8.GetBytes(Question), name, AskRelay.Connect);

        Assert.True(window.Join(TimeSpan.FromSeconds(10)));
        Assert.Equal(Question, Encoding.UTF8.GetString(read!));
        Assert.Equal(answer, back);
    }

    [Fact]
    public void The_configuration_names_the_program_and_the_verb_and_nothing_of_the_pipe()
    {
        var text = AskRelay.ConfigText(@"C:\Program Files\AxKit\AxKit.exe");

        using var document = JsonDocument.Parse(text);
        var server = document.RootElement.GetProperty("mcpServers").GetProperty(AskRelay.Server);
        Assert.Equal(@"C:\Program Files\AxKit\AxKit.exe", server.GetProperty("command").GetString());
        Assert.Equal([AskRelay.Verb], server.GetProperty("args").EnumerateArray().Select(argument => argument.GetString()));
        // A question waits for the user: the server's own limit of a call is named, far past the thirty minutes
        // after which Claude Code ends a call of a server that says nothing (measured, SM-7.3).
        Assert.Equal(AskRelay.CallTimeoutMs, server.GetProperty("timeout").GetInt32());
        Assert.True(AskRelay.CallTimeoutMs >= 24 * 60 * 60 * 1000);
        // The pipe's name travels in the environment alone: never in a file.
        Assert.False(server.TryGetProperty("env", out _));
        Assert.DoesNotContain(AskRelay.PipePrefix, text);
    }

    [Fact]
    public void The_configuration_is_written_when_it_is_missing_or_names_another_program_and_left_when_it_is_right()
    {
        var folder = Path.Combine(Path.GetTempPath(), "axchatcloud-tests", Guid.NewGuid().ToString("N"));
        var file = Path.Combine(folder, "AxKit", "claude-ask.json");
        try
        {
            // Missing, with its folder: written.
            Assert.True(AskRelay.WriteConfig(file, @"C:\one\AxKit.exe"));
            Assert.Equal(AskRelay.ConfigText(@"C:\one\AxKit.exe"), File.ReadAllText(file));
            // UTF-8 without a mark: Claude Code reads the file as JSON from its first byte.
            Assert.Equal((byte)'{', File.ReadAllBytes(file)[0]);

            // Right as it is: not written again.
            var written = File.GetLastWriteTimeUtc(file);
            Assert.False(AskRelay.WriteConfig(file, @"C:\one\AxKit.exe"));
            Assert.Equal(written, File.GetLastWriteTimeUtc(file));

            // Another program file (another build, a copy that moved): written for this one.
            Assert.True(AskRelay.WriteConfig(file, @"D:\two\AxKit.exe"));
            Assert.Equal(AskRelay.ConfigText(@"D:\two\AxKit.exe"), File.ReadAllText(file));

            // Nothing is left beside it.
            Assert.Equal([file], Directory.GetFiles(Path.GetDirectoryName(file)!));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void A_name_of_the_questions_pipe_is_no_name_of_the_hooks_pipe()
    {
        var name = AskRelay.NewPipeName("S-1-5-21-0f");
        Assert.StartsWith(AskRelay.PipePrefix, name);
        Assert.True(HookFrame.TryParseVariable(name, AskRelay.PipePrefix, out var parsed, out var server));
        Assert.Equal(name, parsed);
        // The name carries the process that makes it, which serves the pipe: its id and its creation time.
        Assert.Equal(ThisProcess(), server);
        // Each relay takes its own kind of pipe alone.
        Assert.False(HookFrame.TryParseVariable(name, OtherPipePrefix, out _, out _));
    }

    /// <summary>
    /// The creation time is Windows' own, read the same every time: the value .NET gives as the process's start
    /// (converted back to Windows' form) and the one the relay reads for the window's id, by the one reading both
    /// sides use (<see cref="AskRelay.CreatedAt"/>).
    /// </summary>
    [Fact]
    public void The_creation_time_is_windows_own_and_the_same_at_every_reading()
    {
        var id = (uint)Environment.ProcessId;
        var created = AskRelay.CreatedAt(id);
        Assert.NotNull(created);
        Assert.Equal(created, AskRelay.CreatedAt(id));
        using var self = System.Diagnostics.Process.GetCurrentProcess();
        Assert.Equal(self.StartTime.ToFileTimeUtc(), created);
    }

    /// <summary>The prefix of another kind of pipe: the hooks' pipe's, a pipe axKit does not make.</summary>
    private const string OtherPipePrefix = "AxKit-hook-";

    /// <summary>A stream that is read from one side and written to another, as a pipe's two directions are.</summary>
    private sealed class TwoWay(Stream toRead) : Stream
    {
        public MemoryStream Written { get; } = new();

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => true;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => toRead.Read(buffer, offset, count);

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => Written.Write(buffer, offset, count);
    }
}
