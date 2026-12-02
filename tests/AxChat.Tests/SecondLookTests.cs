using System.Net;
using System.Text;
using AxChat.Core;
using AxKit.Core;

namespace AxChat.Tests;

/// <summary>
/// What the second look at axChat's first batch found (2026-11-30; its probes P01 to P05 made tests here): a malformed
/// chunk never leaves a reply without its end (M1), a reply whose finish arrived is finished when the connection drops
/// before <c>[DONE]</c> (M3), the stream's lines as the standard ends them (L2), the model list's own failure kinds
/// (L5), and the pure rules the window takes its decisions from: the address (M2), the caution (L1), the key refused
/// (L3), the kept keys read once (L4), a message taken back and written out (L6).
/// </summary>
public sealed class SecondLookTests : IDisposable
{
    private static readonly Uri Local = new("https://127.0.0.1:9931");

    private readonly TempFolder _temp = new("axChat");

    public void Dispose() => _temp.Dispose();

    private static Stream Bytes(string text) => new MemoryStream(Encoding.UTF8.GetBytes(text));

    private static int Ends(IEnumerable<ChatEvent> events) => events.Count(one => one.Kind is ChatEventKind.Finished or ChatEventKind.Failed);

    private static HttpClient Answering(string body, string type) => new(new PlayingHandler((_, _) =>
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) };
        response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(type);
        return Task.FromResult(response);
    }));

    // ---- M1 ----

    [Fact]
    public async Task A_choice_that_is_no_object_gives_nothing_and_the_reply_still_ends()
    {
        // P01: "choices":[1] threw out of the reading, and the reply had no end.
        var events = new List<ChatEvent>();
        await ChatRun.ReadStream(Bytes("data: {\"choices\":[{\"delta\":{\"content\":\"Hi\"}}]}\n\ndata: {\"choices\":[1]}\n\ndata: [DONE]\n\n"), events.Add, CancellationToken.None);

        Assert.Equal([ChatEvent.Words("Hi"), ChatEvent.Ended(FinishReason.Ended)], events);
    }

    [Fact]
    public void A_tool_call_that_is_no_object_gives_nothing()
    {
        // P02: a tool call written as a string threw.
        Assert.Empty(OpenAiChat.Read(new StreamEvent(string.Empty, "{\"choices\":[{\"delta\":{\"tool_calls\":[\"x\", 3]}}]}")));
        Assert.Equal([ChatEvent.Failure("The server's answer was no chat reply")], OpenAiChat.ReadWhole("{\"choices\":[7]}"));
        Assert.Equal([ChatEvent.Failure("The server's answer was no chat reply")], OpenAiChat.ReadWhole("{\"choices\":[{\"message\":\"words\"}]}"));
    }

    [Theory]
    [InlineData("data: {\"choices\":[1]}\n\n", "text/event-stream")]
    [InlineData("{\"choices\":[7]}", "application/json")]
    public async Task A_malformed_answer_through_the_request_ends_once(string body, string type)
    {
        // P03: through ReplyAsync, a stream and a whole answer alike.
        var events = new List<ChatEvent>();
        var thrown = await Record.ExceptionAsync(() => ChatRun.ReplyAsync(Answering(body, type), Local, null, "{}", events.Add, CancellationToken.None));

        Assert.Null(thrown);
        Assert.Equal(1, Ends(events));
    }

    [Fact]
    public async Task Whatever_else_the_answer_throws_the_reply_ends_as_unreadable()
    {
        // The last guard: an exception of no kind the request expects.
        var client = new HttpClient(new PlayingHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new FailingStream(new InvalidOperationException("no"))) };
            response.Content.Headers.TryAddWithoutValidation("Content-Type", "text/event-stream");
            return Task.FromResult(response);
        }));
        var events = new List<ChatEvent>();
        await ChatRun.ReplyAsync(client, Local, null, "{}", events.Add, CancellationToken.None);

        Assert.Equal([ChatEvent.Failure(ChatErrors.Unreadable)], events);
    }

    // ---- M3 ----

    [Fact]
    public async Task A_finish_read_before_the_connection_dropped_is_the_end()
    {
        // P05: the finish came, then the connection was reset before [DONE].
        var client = new HttpClient(new PlayingHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(new FailingStream(new IOException("reset"), Encoding.UTF8.GetBytes("data: {\"choices\":[{\"delta\":{\"content\":\"All of it.\"}}]}\n\ndata: {\"choices\":[{\"delta\":{},\"finish_reason\":\"stop\"}]}\n\n"))),
            };
            response.Content.Headers.TryAddWithoutValidation("Content-Type", "text/event-stream");
            return Task.FromResult(response);
        }));
        var events = new List<ChatEvent>();
        await ChatRun.ReplyAsync(client, Local, null, "{}", events.Add, CancellationToken.None);

        Assert.Equal([ChatEvent.Words("All of it."), ChatEvent.Ended(FinishReason.Ended)], events);
    }

    [Fact]
    public async Task A_connection_dropped_before_any_finish_still_broke_off()
    {
        var events = new List<ChatEvent>();
        await ChatRun.ReplyAsync(new HttpClient(new PlayingHandler((_, _) =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new FailingStream(new IOException("reset"), Encoding.UTF8.GetBytes("data: {\"choices\":[{\"delta\":{\"content\":\"Half\"}}]}\n\n"))) };
            response.Content.Headers.TryAddWithoutValidation("Content-Type", "text/event-stream");
            return Task.FromResult(response);
        })), Local, null, "{}", events.Add, CancellationToken.None);

        Assert.Equal([ChatEvent.Words("Half"), ChatEvent.Failure(ChatErrors.BrokeOff)], events);
    }

    // ---- L2 ----

    [Fact]
    public void A_carriage_return_alone_ends_a_line()
    {
        // P04: the standard ends a line with CRLF, LF or CR alone; a CRLF split across two reads is one end.
        var lines = new StreamLines();
        Assert.Equal([new StreamEvent(string.Empty, "x"), new StreamEvent(string.Empty, "y")], lines.Feed(Encoding.UTF8.GetBytes("data: x\r\rdata: y\r\r")));

        var split = new StreamLines();
        var events = new List<StreamEvent>();
        events.AddRange(split.Feed(Encoding.UTF8.GetBytes("data: a\r")));
        events.AddRange(split.Feed(Encoding.UTF8.GetBytes("\ndata: b\r\n\r")));
        events.AddRange(split.Feed(Encoding.UTF8.GetBytes("\n")));
        Assert.Equal([new StreamEvent(string.Empty, "a\nb")], events);
    }

    [Fact]
    public void A_byte_order_mark_at_the_start_is_dropped()
    {
        var lines = new StreamLines();
        Assert.Equal([new StreamEvent(string.Empty, "x")], lines.Feed([0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("data: x\n\n")]));
    }

    [Fact]
    public void Nothing_after_done_is_an_event()
    {
        var lines = new StreamLines();
        Assert.Empty(lines.Feed(Encoding.UTF8.GetBytes("data: [DONE]\n\ndata: {\"choices\":[{\"delta\":{\"content\":\"late\"}}]}\n\n")));
        Assert.True(lines.Done);
    }

    // ---- L5 ----

    [Fact]
    public async Task A_model_list_cut_off_or_cancelled_answers_with_its_failure()
    {
        var cut = new HttpClient(new PlayingHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new FailingStream(new IOException("reset"), Encoding.UTF8.GetBytes("{\"data\":["))) })));
        Assert.Equal(ChatErrors.AnswerBrokeOff, (await ChatRun.ModelsAsync(cut, Local, null, CancellationToken.None)).Failure);

        // The window closes while the server has not answered yet.
        using var closing = new CancellationTokenSource();
        var waiting = new HttpClient(new PlayingHandler(async (_, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }));
        closing.CancelAfter(50);
        Assert.Equal(ChatErrors.Cancelled, (await ChatRun.ModelsAsync(waiting, Local, null, closing.Token)).Failure);
    }

    // ---- M2, L3, L4 ----

    [Fact]
    public void The_same_server_is_its_address_a_last_slash_aside()
    {
        Assert.True(AddressRule.Same(AddressRule.Check("127.0.0.1:9931").Address!, AddressRule.Check("https://127.0.0.1:9931/").Address!));
        Assert.True(AddressRule.Same(AddressRule.Check("https://LOCALHOST:9931/api").Address!, AddressRule.Check("https://localhost:9931/api/").Address!));
        Assert.False(AddressRule.Same(AddressRule.Check("https://127.0.0.1:9931").Address!, AddressRule.Check("https://127.0.0.1:9932").Address!));
        Assert.False(AddressRule.Same(AddressRule.Check("https://127.0.0.1:9931/a").Address!, AddressRule.Check("https://127.0.0.1:9931/b").Address!));
    }

    [Fact]
    public void A_key_is_refused_by_401_and_403_alone()
    {
        Assert.True(ChatKeys.Refused(401));
        Assert.True(ChatKeys.Refused(403));
        Assert.False(ChatKeys.Refused(400));
        Assert.False(ChatKeys.Refused(0));
    }

    [Fact]
    public void The_kept_keys_are_read_once_by_their_names()
    {
        var folder = Path.Combine(_temp.Path, "keys");
        var address = AddressRule.Check("https://127.0.0.1:9931").Address!;
        Assert.Empty(ChatKeys.KeptNames(folder));

        Assert.True(ChatKeys.Keep(folder, address, "fixture-key-not-secret"));
        File.WriteAllText(Path.Combine(folder, "0123456789abcdef0123456789abcdef.key"), "not this account's");
        var kept = ChatKeys.KeptNames(folder);

        // Only the key this account can read is named; the name is the file's, found without the disk.
        Assert.Equal([ChatKeys.NameFor(address)], kept);
        Assert.Equal(ChatKeys.FileFor(folder, address), Path.Combine(folder, ChatKeys.NameFor(address)));
    }

    // ---- L1, L6 ----

    [Fact]
    public void The_caution_is_written_for_each_new_model_and_again_after_a_new_conversation()
    {
        var transcript = new ChatTranscript();
        Assert.True(transcript.AddCaution("model-a"));
        Assert.False(transcript.AddCaution("model-a"));
        Assert.True(transcript.AddCaution("model-b"));
        Assert.Equal(2, transcript.Lines.Count(line => line.Text.StartsWith("System: Every reply under ai:", StringComparison.Ordinal)));

        transcript.Clear();
        Assert.True(transcript.AddCaution("model-b"));
        Assert.Equal("System: " + AiCaution.Replies("model-b"), Assert.Single(transcript.Lines).Text);
    }

    [Fact]
    public void A_message_taken_back_that_could_not_go_into_the_field_is_written_out()
    {
        var transcript = new ChatTranscript();
        transcript.AddTakenBack("First line\r\nsecond line");

        Assert.Equal(["System: " + ChatTranscript.TakenBackLine, "First line", "second line"], transcript.Lines.Select(line => line.Text));
    }
}

/// <summary>A response body that gives its bytes in one read, then throws the exception given.</summary>
internal sealed class FailingStream(Exception thrown, byte[]? first = null) : Stream
{
    private bool _gave = first is null;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        if (_gave)
        {
            throw thrown;
        }

        _gave = true;
        first!.CopyTo(buffer);
        return first!.Length;
    }

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => ValueTask.FromResult(Read(buffer.Span));

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
