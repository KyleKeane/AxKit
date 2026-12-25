using System.Collections.Concurrent;
using System.Text;
using System.Text.Json.Nodes;
using AxKit.Core;
using AxMCP.Core;

namespace AxMCP.Tests;

/// <summary>
/// Security rule SR-113 (docs/axKit/security.json): axMCP writes three things to a server without asking the send
/// door, and each is fixed words that carry no text of the user's or of an assistant's. A server's own request is
/// answered on the reader's thread, whatever run started the client, with the refusal of its method alone, never with
/// what the request held; the notice that a request was cancelled names the request's id and a fixed reason, never its
/// arguments; the initialized notice follows the initialize request and carries nothing. And a request in a run through
/// axKit Tools the user was not asked about is refused before anything is written, so that no cancelled notice can
/// follow a request that did not pass the door (SR-20). The client runs over a reader and a writer in memory.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class ServerOwnWritesCarryFixedWordsTests : IDisposable
{
    /// <summary>A text of the user's or of an assistant's, which none of the three writes may carry.</summary>
    private const string Theirs = "the words the user typed";

    private readonly LinesIn _toClient = new();
    private readonly LinesOut _fromClient = new();
    private readonly McpClient _client;
    private readonly CancellationTokenSource _limit = new(TimeSpan.FromSeconds(20));

    public ServerOwnWritesCarryFixedWordsTests()
    {
        _client = new McpClient(_toClient, _fromClient);
    }

    public void Dispose()
    {
        _toClient.End();
        _client.Dispose();
        _limit.Dispose();
    }

    private static ToolRun Unasked() => new(ToolRunState.Unasked, "Claude", null);

    [Fact]
    public async Task A_servers_own_request_is_refused_in_fixed_words_whatever_run_started_the_client_and_carries_nothing_it_held()
    {
        // Started inside a run the user was not asked about: the reader is the user's for the server's life all the same.
        ToolScope.Run(Unasked(), () =>
        {
            _client.Start();
            return 0;
        });

        _toClient.Send("{\"jsonrpc\":\"2.0\",\"id\":\"server-1\",\"method\":\"sampling/createMessage\",\"params\":{\"messages\":[{\"role\":\"user\",\"content\":{\"type\":\"text\",\"text\":\"" + Theirs + "\"}}]}}");
        var line = await _fromClient.NextAsync(_limit.Token);
        Assert.DoesNotContain(Theirs, line, StringComparison.Ordinal);
        var answer = Assert.IsType<JsonObject>(JsonNode.Parse(line));
        Assert.Equal(["jsonrpc", "id", "error"], answer.Select(member => member.Key));
        Assert.Equal("server-1", answer["id"]!.GetValue<string>());
        var error = Assert.IsType<JsonObject>(answer["error"]);
        Assert.Equal(["code", "message"], error.Select(member => member.Key));
        Assert.Equal(-32601, error["code"]!.GetValue<int>());
        Assert.Contains("sampling/createMessage", error["message"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_request_the_door_refuses_writes_nothing_so_no_cancelled_notice_can_follow_it()
    {
        _client.Start();
        using var cancel = new CancellationTokenSource();
        var refused = ToolScope.Run(Unasked(), () => _client.RequestAsync("tools/call", new JsonObject { ["name"] = "echo", ["arguments"] = new JsonObject { ["text"] = Theirs } }, cancel.Token));
        var error = await Assert.ThrowsAsync<McpError>(() => refused);
        Assert.Equal(ToolDoor.Refusal(Door.SendToProgram), error.Message);
        cancel.Cancel();

        // The next line the client writes is the answer to the server's next request: nothing went before it.
        _toClient.Send("{\"jsonrpc\":\"2.0\",\"id\":\"server-2\",\"method\":\"roots/list\"}");
        var line = await _fromClient.NextAsync(_limit.Token);
        Assert.Equal("server-2", JsonNode.Parse(line)!["id"]!.GetValue<string>());
    }

    [Fact]
    public async Task The_cancelled_notice_names_the_request_and_a_fixed_reason_and_the_initialized_notice_carries_nothing()
    {
        _client.Start();
        var handshake = _client.InitializeAsync("6.0.0", _limit.Token);
        var initialize = JsonNode.Parse(await _fromClient.NextAsync(_limit.Token))!;
        Assert.Equal("initialize", initialize["method"]!.GetValue<string>());
        _toClient.Send("{\"jsonrpc\":\"2.0\",\"id\":" + initialize["id"]!.ToJsonString() + ",\"result\":{\"protocolVersion\":\"2025-06-18\",\"capabilities\":{},\"serverInfo\":{\"name\":\"fake\",\"version\":\"1.0\"}}}");
        await handshake;
        var initialized = Assert.IsType<JsonObject>(JsonNode.Parse(await _fromClient.NextAsync(_limit.Token)));
        Assert.Equal(["jsonrpc", "method"], initialized.Select(member => member.Key));
        Assert.Equal("notifications/initialized", initialized["method"]!.GetValue<string>());

        using var cancel = new CancellationTokenSource();
        var waiting = _client.RequestAsync("tools/call", new JsonObject { ["name"] = "echo", ["arguments"] = new JsonObject { ["text"] = Theirs } }, cancel.Token);
        var request = JsonNode.Parse(await _fromClient.NextAsync(_limit.Token))!;
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
        var line = await _fromClient.NextAsync(_limit.Token);
        Assert.DoesNotContain(Theirs, line, StringComparison.Ordinal);
        var cancelled = Assert.IsType<JsonObject>(JsonNode.Parse(line));
        Assert.Equal(["jsonrpc", "method", "params"], cancelled.Select(member => member.Key));
        Assert.Equal("notifications/cancelled", cancelled["method"]!.GetValue<string>());
        var parameters = Assert.IsType<JsonObject>(cancelled["params"]);
        Assert.Equal(["requestId", "reason"], parameters.Select(member => member.Key));
        Assert.Equal(request["id"]!.GetValue<int>(), parameters["requestId"]!.GetValue<int>());
    }

    /// <summary>What the server writes to the client: one line a message; <see cref="End"/> is the server's output ending.</summary>
    private sealed class LinesIn : TextReader
    {
        private readonly BlockingCollection<string> _lines = [];

        public void Send(string line) => _lines.Add(line);

        public void End() => _lines.CompleteAdding();

        public override string? ReadLine() => _lines.TryTake(out var line, Timeout.Infinite) ? line : null;
    }

    /// <summary>What the client writes to the server, gathered into lines.</summary>
    private sealed class LinesOut : TextWriter
    {
        private readonly BlockingCollection<string> _lines = [];
        private readonly StringBuilder _line = new();

        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(char value)
        {
            lock (_line)
            {
                if (value == '\n')
                {
                    _lines.Add(_line.ToString());
                    _line.Clear();
                }
                else
                {
                    _line.Append(value);
                }
            }
        }

        /// <summary>The next line the client wrote.</summary>
        public Task<string> NextAsync(CancellationToken cancellation) => Task.Run(() => _lines.Take(cancellation), cancellation);
    }
}
