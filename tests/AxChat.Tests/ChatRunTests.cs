using AxChat.Core;

namespace AxChat.Tests;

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
    [InlineData("too-long", "request (6029 tokens) exceeds the available context size (2048 tokens), try increasing it (the server's answer, code 400)")]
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
}
