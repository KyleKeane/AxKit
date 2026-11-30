// The stand-in of a chat server for axChat's window scripts (docs/axChat/SPEC.md CH-9.2; docs/axKit/automation.md
// section 2, "The stand-ins"), beside the stand-ins of Claude Code (StandIn.cs, StreamStandIn.cs). A script that has
// the header line
//
//   # Chat stand-in: <port>
//
// gets, for as long as it plays, a listener on 127.0.0.1:<port> in this runner's own process, which answers every
// request with a recording of tests/fixtures/chat/openai-chat (their README), byte for byte as the real server sent
// it, its reads in their recorded timing; then it closes the connection, as the recorded server did. The script
// chooses the recordings by the address it types into axChat's form:
//
//   http://127.0.0.1:<port>/<models recording>/<reply recording>
//
// so that GET <that address>/v1/models is answered with <models recording>.http and POST
// <that address>/v1/chat/completions with <reply recording>.http ("models/reply-lines", "models-no-key/reply-short",
// "models/bad-request"). Any other request gets a 404 of the stand-in's own. It needs no server, no model and no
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

    private ChatStandIn(int port, string folder, Action<string> say)
    {
        _folder = folder;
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
                var stream = client.GetStream();
                var (method, path) = await ReadRequest(stream);
                var name = Recording(method, path);
                var file = name is null ? null : Path.Combine(_folder, name + ".http");
                if (file is null || !File.Exists(file))
                {
                    _say($"   chat stand-in: {method} answered 404, no recording");
                    const string missing = "{\"error\":{\"message\":\"No recording\",\"code\":404}}";
                    await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 404 Not Found\r\nContent-Type: application/json\r\nConnection: close\r\nContent-Length: {missing.Length}\r\n\r\n{missing}"), _stop.Token);
                    return;
                }

                _say($"   chat stand-in: {method} answered with {name}");
                var bytes = await File.ReadAllBytesAsync(file, _stop.Token);
                var started = Environment.TickCount64;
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
                // The window closed the connection (its stop key) or the script ended: nothing more to send.
            }
        }
    }

    /// <summary>The request's method and path; its headers and body read and left.</summary>
    private static async Task<(string Method, string Path)> ReadRequest(NetworkStream stream)
    {
        var head = new List<byte>();
        var one = new byte[1];
        while (head.Count < 65536 && await stream.ReadAsync(one) == 1)
        {
            head.Add(one[0]);
            if (head.Count >= 4 && head[^4] == '\r' && head[^3] == '\n' && head[^2] == '\r' && head[^1] == '\n')
            {
                break;
            }
        }

        var lines = Encoding.ASCII.GetString([.. head]).Split("\r\n");
        var first = lines[0].Split(' ');
        var length = lines.Select(line => line.Split(':', 2)).Where(parts => parts.Length == 2 && parts[0].Trim().Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
            .Select(parts => int.TryParse(parts[1].Trim(), out var n) ? n : 0).FirstOrDefault();
        var body = new byte[Math.Min(length, 16 * 1024 * 1024)];
        var read = 0;
        while (read < body.Length)
        {
            var n = await stream.ReadAsync(body.AsMemory(read));
            if (n == 0)
            {
                break;
            }

            read += n;
        }

        return (first[0], first.Length > 1 ? first[1] : "/");
    }

    /// <summary>The recording a request is answered with: <c>/&lt;models&gt;/&lt;reply&gt;/v1/models</c> the first, <c>.../v1/chat/completions</c> the second; null for any other.</summary>
    private static string? Recording(string method, string path)
    {
        var parts = path.Split('?')[0].Trim('/').Split('/');
        if (parts.Length != 4 && parts.Length != 5 || parts[2] != "v1" || parts.Any(part => part.Contains("..", StringComparison.Ordinal)))
        {
            return null;
        }

        return (method, parts[3]) switch
        {
            ("GET", "models") when parts.Length == 4 => parts[0],
            ("POST", "chat") when parts.Length == 5 && parts[4] == "completions" => parts[1],
            _ => null,
        };
    }
}
