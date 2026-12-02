// The stand-in of a chat server for axChatLocal's window scripts (docs/axChatLocal/SPEC.md CH-9.2; docs/axKit/automation.md
// section 2, "The stand-ins"), beside the stand-ins of Claude Code (StandIn.cs, StreamStandIn.cs). A script that has
// the header line
//
//   # Chat stand-in: <port>
//
// gets, for as long as it plays, a listener on 127.0.0.1:<port> in this runner's own process, which answers every
// request with a recording of tests/fixtures/chat/openai-chat (their README), byte for byte as the real server sent
// it, its reads in their recorded timing; then it closes the connection, as the recorded server did. The script
// chooses the recordings by the address it types into axChatLocal's form:
//
//   http://127.0.0.1:<port>/<models recording>/<reply recording>
//
// so that GET <that address>/v1/models is answered with <models recording>.http and POST
// <that address>/v1/chat/completions with <reply recording>.http ("models/reply-lines", "models-no-key/reply-short",
// "models/bad-request"); a reply of several recordings joined by '+' answers the address's chat requests in turn,
// the last for every one after it ("models/reply-short+too-long+reply-short"). A models recording written
// "late-<recording>" is answered with <recording> five seconds late ("late-models/reply-short"): a Go that takes a
// while, so that a script can send a message meanwhile (docs/axChatLocal/SPEC.md CH-2.4a). An address of llama.cpp's router, http://127.0.0.1:<port>/router (docs/axChatLocal/SPEC.md
// CH-10.3), is answered with tests/fixtures/chat/llama-router as the router answered: its model list, a load, an
// unload, a load that fails, its chat list and a reply, with the little state a load and an unload change
// (tools/LlamaStandIn/RouterState.cs, which the stand-in of llama-server plays too). Any other request gets a 404 of
// the stand-in's own. It needs no server, no model and no
// network: nothing leaves the computer, and nothing listens but on the loopback address, for the script's time
// alone. The fixtures are found as the stream stand-in finds its recordings: in the repository the runner names
// (StreamStandIn.RepositoryVariable), else the one above this program. It logs nothing of a request but its method
// and the recording it answered with, into the run's console.

using System.Net;
using System.Net.Sockets;
using System.Text;

namespace AxAutomate;

internal sealed class ChatStandIn : IDisposable
{
    /// <summary>The header line that asks for the stand-in, and its port.</summary>
    public const string HeaderPrefix = "# Chat stand-in:";

    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _stop = new();
    private readonly string _folder;
    private readonly Action<string> _say;

    /// <summary>The path an address of llama.cpp's router starts with (<c>http://127.0.0.1:&lt;port&gt;/router</c>).</summary>
    private const string RouterPrefix = "/router";

    /// <summary>A models recording written so is answered <see cref="LateMs"/> late: a Go that takes a while.</summary>
    private const string LatePrefix = "late-";

    /// <summary>How late a <see cref="LatePrefix"/> recording is answered, in milliseconds.</summary>
    private const int LateMs = 5000;

    /// <summary>The router's recordings, tests/fixtures/chat/llama-router.</summary>
    private readonly string _routerFolder;

    /// <summary>The router's state for this script: what a load and an unload changed.</summary>
    private readonly LlamaStandIn.RouterState _router = new();

    private ChatStandIn(int port, string folder, Action<string> say)
    {
        _folder = folder;
        _routerFolder = Path.Combine(Path.GetDirectoryName(folder)!, "llama-router");
        _say = say;
        // Outside call, network, 127.0.0.1: the stand-in of a chat server for one window script, on the loopback address alone.
        _listener = new TcpListener(IPAddress.Loopback, port);
        _listener.Start();
        _ = Task.Run(AcceptLoop);
    }

    /// <summary>The stand-in a script asks for by its header line, started; null when it asks for none.</summary>
    public static ChatStandIn? ForScript(IReadOnlyList<string> lines, Action<string> say)
    {
        var header = lines.FirstOrDefault(line => line.StartsWith(HeaderPrefix, StringComparison.Ordinal));
        if (header is null)
        {
            return null;
        }

        if (!int.TryParse(header[HeaderPrefix.Length..].Trim(), out var port) || port is < 1024 or > 65535)
        {
            throw new ArgumentException($"\"{header}\" needs a port from 1024 to 65535");
        }

        var given = Environment.GetEnvironmentVariable(StreamStandIn.RepositoryVariable);
        var repository = !string.IsNullOrEmpty(given) && File.Exists(Path.Combine(given, "AxKit.sln")) ? given : RunOptions.FindRepository();
        if (repository is null)
        {
            throw new InvalidOperationException("The chat stand-in needs the repository's recordings, and the runner names no repository.");
        }

        var folder = Path.Combine(repository, "tests", "fixtures", "chat", "openai-chat");
        say($"   chat stand-in on 127.0.0.1:{port}");
        return new ChatStandIn(port, folder, say);
    }

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Stop();
    }

    private async Task AcceptLoop()
    {
        while (!_stop.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await _listener.AcceptTcpClientAsync(_stop.Token);
            }
            catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                return;
            }

            _ = Task.Run(() => Answer(client));
        }
    }

    private async Task Answer(TcpClient client)
    {
        using (client)
        {
            try
            {
                await using var stream = client.GetStream();
                var request = await LlamaStandIn.Request.Read(stream);
                var method = request.Method;
                // An address under /router is llama.cpp's router (CH-10.3): its recordings, with the state a load and
                // an unload change (LlamaStandIn's RouterState, which the stand-in of llama-server plays too).
                var routed = request.Path == RouterPrefix || request.Path.StartsWith(RouterPrefix + "/", StringComparison.Ordinal);
                var name = routed ? _router.Recording(method, request.Path[RouterPrefix.Length..], request.Body) : Recording(method, request.Path);
                var late = !routed && name is not null && name.StartsWith(LatePrefix, StringComparison.Ordinal);
                if (late)
                {
                    name = name![LatePrefix.Length..];
                }

                var file = name is null ? null : Path.Combine(routed ? _routerFolder : _folder, name + ".http");
                if (file is null || !File.Exists(file))
                {
                    _say($"   chat stand-in: {method} answered 404, no recording");
                    const string missing = "{\"error\":{\"message\":\"No recording\",\"code\":404}}";
                    await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 404 Not Found\r\nContent-Type: application/json\r\nConnection: close\r\nContent-Length: {missing.Length}\r\n\r\n{missing}"), _stop.Token);
                    return;
                }

                _say($"   chat stand-in: {method} answered with {name}{(late ? ", late" : string.Empty)}");
                var bytes = await File.ReadAllBytesAsync(file, _stop.Token);
                var started = Environment.TickCount64 + (late ? LateMs : 0);
                foreach (var line in await File.ReadAllLinesAsync(file + ".chunks.txt", _stop.Token))
                {
                    if (line.Length == 0 || !char.IsDigit(line[0]))
                    {
                        continue;
                    }

                    var parts = line.Split(' ');
                    var (offset, length, ms) = (int.Parse(parts[0]), int.Parse(parts[1]), int.Parse(parts[2]));
                    var wait = started + ms - Environment.TickCount64;
                    if (wait > 0)
                    {
                        await Task.Delay((int)wait, _stop.Token);
                    }

                    await stream.WriteAsync(bytes.AsMemory(offset, length), _stop.Token);
                    await stream.FlushAsync(_stop.Token);
                }
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
            {
                // The window closed the connection (its stop key), or the script ended: nothing more to send.
            }
        }
    }

    /// <summary>How many chat requests each address of the script has had, for a reply recording of several (<see cref="Recording"/>).</summary>
    private readonly Dictionary<string, int> _replies = new(StringComparer.Ordinal);

    /// <summary>
    /// The recording a request is answered with: <c>/&lt;models&gt;/&lt;reply&gt;/v1/models</c> the first,
    /// <c>.../v1/chat/completions</c> the second; null for any other. A reply of several recordings joined by <c>+</c>
    /// ("reply-short+too-long+reply-short", docs/axChatLocal/SPEC.md CH-5.2) answers the address's first chat request with
    /// the first, the second with the second, and every one after the last with the last.
    /// </summary>
    private string? Recording(string method, string path)
    {
        var parts = path.Split('?')[0].Trim('/').Split('/');
        if (parts.Length != 4 && parts.Length != 5 || parts[2] != "v1" || parts.Any(part => part.Contains("..", StringComparison.Ordinal)))
        {
            return null;
        }

        switch (method, parts[3])
        {
            case ("GET", "models") when parts.Length == 4:
                return parts[0];
            case ("POST", "chat") when parts.Length == 5 && parts[4] == "completions":
                var replies = parts[1].Split('+');
                int count;
                lock (_replies)
                {
                    count = _replies.GetValueOrDefault(parts[0] + "/" + parts[1]);
                    _replies[parts[0] + "/" + parts[1]] = count + 1;
                }

                return replies[Math.Min(count, replies.Length - 1)];
            default:
                return null;
        }
    }
}
