using AxChatLocal.Core;

namespace AxChatLocal.Tests;

/// <summary>
/// The requests (<see cref="ChatRun"/>, SPEC.md CH-2.2, CH-2.3, CH-4), through an HTTP client whose handler plays
/// llama.cpp's recordings in their recorded pieces: where each goes, the key, the reply read as it comes, the ends and
/// the failures in the server's words.
/// </summary>
public sealed class ChatRunTests
{
    private static readonly Uri Local = new("http://127.0.0.1:9931");

    private static async Task<List<ChatEvent>> Reply(HttpClient client, string? key = null, CancellationToken stop = default)
    {
        var events = new List<ChatEvent>();
        await ChatRun.ReplyAsync(client, Local, key, "{}", events.Add, stop);
        return events;
    }

    [Fact]
    public async Task The_model_list_is_asked_at_its_address_with_the_key()
    {
        var (client, handler) = PlayingHandler.Playing("models");
        var answer = await ChatRun.ModelsAsync(client, new Uri("http://127.0.0.1:9931/api"), "fixture-key-not-secret", CancellationToken.None);

        Assert.Null(answer.Failure);
        Assert.Equal(200, answer.Status);
        Assert.Single(answer.Models!);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("http://127.0.0.1:9931/api/v1/models", request.Uri.AbsoluteUri);
        Assert.Equal("Bearer fixture-key-not-secret", request.Authorization);
    }

    [Theory]
    [InlineData("models-no-key", 401, "The key was not accepted. The server said: Invalid API Key")]
    [InlineData("loading", 503, "Loading model (the server's answer, code 503)")]
    [InlineData("not-found", 404, "No chat API answered at this address (404). The server said: File Not Found")]
    public async Task A_failed_model_list_says_the_servers_words(string recording, int status, string words)
    {
        var (client, handler) = PlayingHandler.Playing(recording);
        var answer = await ChatRun.ModelsAsync(client, Local, null, CancellationToken.None);

        Assert.Equal(status, answer.Status);
        Assert.Equal(words, answer.Failure);
        Assert.Null(handler.Requests[0].Authorization);
    }

    [Fact]
    public async Task A_server_that_cannot_be_reached_says_so_with_its_host()
    {
        var client = new HttpClient(new PlayingHandler((_, _) => throw new HttpRequestException("No connection could be made because the target machine actively refused it.")));
        var answer = await ChatRun.ModelsAsync(client, Local, null, CancellationToken.None);
        Assert.Equal("The server at 127.0.0.1 could not be reached: No connection could be made because the target machine actively refused it", answer.Failure);

        var events = await Reply(client);
        Assert.Equal(ChatEventKind.Failed, Assert.Single(events).Kind);
    }

    [Fact]
    public async Task A_reply_is_posted_to_the_chat_path_and_ends_once_with_the_servers_end()
    {
        var (client, handler) = PlayingHandler.Playing("reply-short");
        var events = await Reply(client, "fixture-key-not-secret");

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("http://127.0.0.1:9931/v1/chat/completions", request.Uri.AbsoluteUri);
        Assert.Equal("Bearer fixture-key-not-secret", request.Authorization);
        Assert.Equal(14, events.Count(one => one.Kind == ChatEventKind.Text));
        // The usage the server sent after its finish comes before the one end.
        Assert.Equal(ChatEventKind.Usage, events[^2].Kind);
        Assert.Equal(ChatEvent.Ended(FinishReason.Ended), events[^1]);
        Assert.Single(events, one => one.Kind is ChatEventKind.Finished or ChatEventKind.Failed);
    }

    [Fact]
    public async Task A_reply_cut_before_its_end_is_a_failure_and_keeps_what_came()
    {
        var (client, _) = PlayingHandler.Playing("reply-stopped");
        var events = await Reply(client);

        Assert.StartsWith("Sure! Here is the count", string.Concat(events.Where(one => one.Kind == ChatEventKind.Text).Select(one => one.Text)), StringComparison.Ordinal);
        Assert.Equal(ChatEvent.Failure(ChatErrors.BrokeOff), events[^1]);
    }

    [Fact]
    public async Task The_stop_key_ends_a_reply_at_once_as_stopped()
    {
        var recording = Recording.Read("reply-lines");
        using var stop = new CancellationTokenSource();
        var client = new HttpClient(new PlayingHandler((_, _) =>
        {
            // The first three pieces, then a server that writes nothing more.
            var response = recording.Answer();
            response.Content = new StreamContent(new PieceStream(recording.Pieces.Take(3).ToList(), waitAtEnd: true));
            response.Content.Headers.TryAddWithoutValidation("Content-Type", "text/event-stream");
            return Task.FromResult(response);
        }));
        var events = new List<ChatEvent>();
        var running = ChatRun.ReplyAsync(client, Local, null, "{}", one =>
        {
            events.Add(one);
            if (one.Kind == ChatEventKind.Text)
            {
                stop.Cancel();
            }
        }, stop.Token);

        await running.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(ChatEvent.Ended(FinishReason.Stopped), events[^1]);
        Assert.Single(events, one => one.Kind is ChatEventKind.Finished or ChatEventKind.Failed);
    }

    [Theory]
    [InlineData("bad-request", "Expected 'messages' to be an array (the server's answer, code 400)")]
    [InlineData("wrong-key", "The key was not accepted. The server said: Invalid API Key")]
    [InlineData("loading", "Loading model (the server's answer, code 503)")]
    public async Task A_refused_request_is_one_failure_in_the_servers_words(string recording, string words)
    {
        var (client, _) = PlayingHandler.Playing(recording);
        Assert.Equal([ChatEvent.Failure(words)], await Reply(client));
    }

    [Fact]
    public void A_limit_of_requests_says_how_long_to_wait_and_that_nothing_is_sent_again()
    {
        Assert.Equal("The server limits requests and asks to wait 20 seconds. Nothing is sent again by itself. The server said: slow down", ChatErrors.ForStatus(429, "slow down", 20));
    }

    [Fact]
    public async Task A_host_refused_as_it_is_connected_to_is_said_in_the_address_rules_words_alone()
    {
        // The window's client refuses a host whose addresses are not all local as each connection is made (CH-7.2);
        // .NET hands that refusal on as the inner exception of the request's failure.
        foreach (var refusal in new[] { AddressRule.NotLocalWords("studio.local"), AddressRule.PlainHttpWords("studio.local") })
        {
            var client = new HttpClient(new PlayingHandler((_, _) => throw new HttpRequestException("studio.local:1234", new HttpRequestException(refusal))));

            var answer = await ChatRun.ModelsAsync(client, new Uri("http://studio.local:1234"), null, CancellationToken.None);

            Assert.Equal(refusal, answer.Failure);
            var events = new List<ChatEvent>();
            await ChatRun.ReplyAsync(client, new Uri("http://studio.local:1234"), null, "{}", events.Add, CancellationToken.None);
            Assert.Equal([ChatEvent.Failure(refusal)], events);
        }
    }

    [Fact]
    public async Task A_certificate_Windows_does_not_verify_is_said_in_Windows_words()
    {
        var client = new HttpClient(new PlayingHandler((_, _) => throw new HttpRequestException("The SSL connection could not be established, see inner exception.",
            new System.Security.Authentication.AuthenticationException("The remote certificate is invalid according to the validation procedure."))));

        var answer = await ChatRun.ModelsAsync(client, new Uri("https://studio.local:1234"), null, CancellationToken.None);

        Assert.Equal("The server at studio.local could not be reached: The remote certificate is invalid according to the validation procedure", answer.Failure);
    }

    private static Stream Bytes(string text) => new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text));

    private static HttpClient Answering(string body, string type) => new(new PlayingHandler((_, _) =>
    {
        var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StringContent(body) };
        response.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(type);
        return Task.FromResult(response);
    }));

    /// <summary>A client whose answer is a stream that gives <paramref name="first"/>, then throws.</summary>
    private static HttpClient Failing(Exception thrown, string? first = null) => new(new PlayingHandler((_, _) =>
    {
        var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StreamContent(new FailingStream(thrown, first is null ? null : System.Text.Encoding.UTF8.GetBytes(first))) };
        response.Content.Headers.TryAddWithoutValidation("Content-Type", "text/event-stream");
        return Task.FromResult(response);
    }));

    [Fact]
    public async Task A_choice_that_is_no_object_gives_nothing_and_the_reply_still_ends()
    {
        var events = new List<ChatEvent>();
        await ChatRun.ReadStream(Bytes("data: {\"choices\":[{\"delta\":{\"content\":\"Hi\"}}]}\n\ndata: {\"choices\":[1]}\n\ndata: [DONE]\n\n"), events.Add, CancellationToken.None);

        Assert.Equal([ChatEvent.Words("Hi"), ChatEvent.Ended(FinishReason.Ended)], events);
    }

    [Theory]
    [InlineData("data: {\"choices\":[1]}\n\n", "text/event-stream")]
    [InlineData("{\"choices\":[7]}", "application/json")]
    public async Task A_malformed_answer_through_the_request_ends_once(string body, string type)
    {
        var events = new List<ChatEvent>();
        var thrown = await Record.ExceptionAsync(() => ChatRun.ReplyAsync(Answering(body, type), Local, null, "{}", events.Add, CancellationToken.None));

        Assert.Null(thrown);
        Assert.Single(events, one => one.Kind is ChatEventKind.Finished or ChatEventKind.Failed);
    }

    [Fact]
    public async Task Whatever_else_the_answer_throws_the_reply_ends_as_unreadable()
    {
        // The last guard: an exception of no kind the request expects.
        Assert.Equal([ChatEvent.Failure(ChatErrors.Unreadable)], await Reply(Failing(new InvalidOperationException("no"))));
    }

    [Fact]
    public async Task A_finish_read_before_the_connection_dropped_is_the_end()
    {
        // The finish came, then the connection was reset before [DONE].
        var events = await Reply(Failing(new IOException("reset"), "data: {\"choices\":[{\"delta\":{\"content\":\"All of it.\"}}]}\n\ndata: {\"choices\":[{\"delta\":{},\"finish_reason\":\"stop\"}]}\n\n"));

        Assert.Equal([ChatEvent.Words("All of it."), ChatEvent.Ended(FinishReason.Ended)], events);
    }

    [Fact]
    public async Task A_connection_dropped_before_any_finish_still_broke_off()
    {
        var events = await Reply(Failing(new IOException("reset"), "data: {\"choices\":[{\"delta\":{\"content\":\"Half\"}}]}\n\n"));

        Assert.Equal([ChatEvent.Words("Half"), ChatEvent.Failure(ChatErrors.BrokeOff)], events);
    }

    [Fact]
    public async Task A_model_list_cut_off_or_cancelled_answers_with_its_failure()
    {
        var cut = new HttpClient(new PlayingHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new StreamContent(new FailingStream(new IOException("reset"), System.Text.Encoding.UTF8.GetBytes("{\"data\":["))) })));
        Assert.Equal(ChatErrors.AnswerBrokeOff, (await ChatRun.ModelsAsync(cut, Local, null, CancellationToken.None)).Failure);

        // The window closes while the server has not answered yet.
        using var closing = new CancellationTokenSource();
        var waiting = new HttpClient(new PlayingHandler(async (_, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK);
        }));
        closing.CancelAfter(50);
        Assert.Equal(ChatErrors.Cancelled, (await ChatRun.ModelsAsync(waiting, Local, null, closing.Token)).Failure);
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
