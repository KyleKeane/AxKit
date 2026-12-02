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
//   https://127.0.0.1:<port>/<models recording>/<reply recording>
//
// It speaks https alone, as axChat does (batch C5), with a certificate it makes for 127.0.0.1 at its start, which no
// authority vouches for: the first connection of a window asks "Trust this certificate for 127.0.0.1?", and a script
// answers it. A models recording written "renew-<recording>" makes the stand-in take a second certificate of its own
// once it has answered it, for every connection after: the changed certificate axChat refuses.
//
// so that GET <that address>/v1/models is answered with <models recording>.http and POST
// <that address>/v1/chat/completions with <reply recording>.http ("models/reply-lines", "models-no-key/reply-short",
// "models/bad-request"); a reply of several recordings joined by '+' answers the address's chat requests in turn,
// the last for every one after it ("models/reply-short+too-long+reply-short"). A models recording written
// "late-<recording>" is answered with <recording> five seconds late ("late-models/reply-short"): a Go that takes a
// while, so that a script can send a message meanwhile (docs/axChat/SPEC.md CH-2.4a). An address of llama.cpp's router, http://127.0.0.1:<port>/router (docs/axChat/SPEC.md
// CH-10.3), is answered with tests/fixtures/chat/llama-router as the router answered: its model list, a load, an
// unload, a load that fails, its chat list and a reply, with the little state a load and an unload change
// (tools/LlamaStandIn/RouterState.cs, which the stand-in of llama-server plays too). Any other request gets a 404 of
// the stand-in's own. It needs no server, no model and no
// network: nothing leaves the computer, and nothing listens but on the loopback address, for the script's time
// alone. The fixtures are found as the stream stand-in finds its recordings: in the repository the runner names
// (StreamStandIn.RepositoryVariable), else the one above this program. It logs nothing of a request but its method
// and the recording it answered with, into the run's console.

using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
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

    /// <summary>A models recording written so makes the stand-in take its second certificate once it has answered it.</summary>
    private const string RenewPrefix = "renew-";

    /// <summary>The certificate the stand-in answers with: the first until a <see cref="RenewPrefix"/> recording was answered, then the second.</summary>
    private volatile X509Certificate2 _certificate;

    private readonly X509Certificate2 _second;

    private ChatStandIn(int port, string folder, Action<string> say)
    {
        _certificate = TestCertificate();
        _second = TestCertificate();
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

    /// <summary>
    /// A certificate of the stand-in's own for 127.0.0.1, made new for each script, which no authority vouches for (C5);
    /// read back from a PKCS#12 of its own, since Windows' TLS takes no key made in memory alone. Never written to disk.
    /// </summary>
    private static X509Certificate2 TestCertificate()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=axKit's chat stand-in", key, HashAlgorithmName.SHA256);
        var names = new SubjectAlternativeNameBuilder();
        names.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(names.Build());
        using var made = request.CreateSelfSigned(DateTimeOffset.Now.AddMinutes(-5), DateTimeOffset.Now.AddDays(1));
        return X509CertificateLoader.LoadPkcs12(made.Export(X509ContentType.Pfx), null);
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
                // C5: https alone, as axChat speaks it, with the stand-in's certificate of the moment.
                await using var stream = new SslStream(client.GetStream(), leaveInnerStreamOpen: false);
                await stream.AuthenticateAsServerAsync(_certificate, clientCertificateRequired: false, checkCertificateRevocation: false);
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

                var renew = !routed && name is not null && name.StartsWith(RenewPrefix, StringComparison.Ordinal);
                if (renew)
                {
                    name = name![RenewPrefix.Length..];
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

                if (renew)
                {
                    // Every connection after this answer gets the second certificate: a changed one, which axChat refuses.
                    _say("   chat stand-in: its certificate changed");
                    _certificate = _second;
                }
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException or AuthenticationException)
            {
                // The window closed the connection (its stop key), refused the certificate, or the script ended: nothing more to send.
            }
        }
    }

    /// <summary>How many chat requests each address of the script has had, for a reply recording of several (<see cref="Recording"/>).</summary>
    private readonly Dictionary<string, int> _replies = new(StringComparer.Ordinal);

    /// <summary>
    /// The recording a request is answered with: <c>/&lt;models&gt;/&lt;reply&gt;/v1/models</c> the first,
    /// <c>.../v1/chat/completions</c> the second; null for any other. A reply of several recordings joined by <c>+</c>
    /// ("reply-short+too-long+reply-short", docs/axChat/SPEC.md CH-5.2) answers the address's first chat request with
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
