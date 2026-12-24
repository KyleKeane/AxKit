using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The chat client of <see cref="AxKitHttp.ForChat"/> (docs/axChatLocal/SPEC.md CH-7.2), tried against listeners of
/// the test's own on this computer's loopback: an https connection makes Windows fetch nothing for the server's
/// certificate, and nothing a server sets comes back to it as a cookie. Nothing here leaves this computer.
/// </summary>
public sealed class AxKitHttpTests
{
    [Fact]
    public async Task An_https_connection_fetches_nothing_for_the_servers_certificate()
    {
        // The address the server's certificate names for its issuer's certificate, for its revocation list and for
        // its OCSP answer: a listener of this test, which counts who connects.
        using var named = new Listener("HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
        using var certificate = LeafNaming(named.Port);
        using var server = new TlsServer(certificate);
        using var client = AxKitHttp.ForChat((_, _) => [IPAddress.Loopback]);

        // The test's own server asks that address once, at its first connection (Windows' TLS looks for the issuer
        // of the certificate it shows; measured 2026-12-02), so one connection is made first, by a client that
        // fetches nothing, and what the listener counted by then is the server's own.
        await HandshakeAsync(server.Port, new X509ChainPolicy { DisableCertificateDownloads = true, RevocationMode = X509RevocationMode.NoCheck });
        var before = named.Count;

        var failure = await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync($"https://127.0.0.1:{server.Port}/v1/models"));

        // The client had the certificate and judged it by Windows' verdict: its issuer is not known, so it is refused.
        var refusal = Assert.IsType<AuthenticationException>(failure.InnerException);
        Assert.Contains("PartialChain", refusal.Message, StringComparison.Ordinal);
        Assert.Equal(before, named.Count);

        // And the listener would have seen it: a client without the rule does ask that address for the issuer.
        await HandshakeAsync(server.Port, null);
        Assert.True(named.Count > before, "A client with .NET's own rule asked nothing of the address the certificate names, so this test shows nothing on this computer.");
    }

    /// <summary>One TLS connection to the test's server by a client that judges its certificate by <paramref name="policy"/> (.NET's own rule when null) and goes on whatever the verdict.</summary>
    private static async Task HandshakeAsync(int port, X509ChainPolicy? policy)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, port);
        using var tls = new SslStream(client.GetStream());
        await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
        {
            TargetHost = "127.0.0.1",
            CertificateChainPolicy = policy,
            RemoteCertificateValidationCallback = (_, _, _, _) => true,
        });
    }

    [Fact]
    public async Task A_cookie_a_server_sets_is_never_sent_back()
    {
        using var server = new Listener("HTTP/1.1 200 OK\r\nSet-Cookie: kept=1; Path=/\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
        using var client = AxKitHttp.ForChat((_, _) => [IPAddress.Loopback]);

        using var first = await client.GetAsync($"http://127.0.0.1:{server.Port}/v1/models");
        using var second = await client.GetAsync($"http://127.0.0.1:{server.Port}/v1/models");

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(2, server.Requests.Count);
        Assert.All(server.Requests, request => Assert.DoesNotContain("cookie", request, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task The_download_client_follows_no_redirect_keeps_no_cookie_and_sends_the_user_agent_alone()
    {
        // axChatLocal's download of the model (docs/axChatLocal/SPEC.md CH-10.4a): the client itself, against a listener
        // of this test's own; the download's loop adds the rule of the hosts, which its own tests hold.
        using var server = new Listener("HTTP/1.1 302 Found\r\nLocation: https://elsewhere.example.org/file\r\nSet-Cookie: kept=1; Path=/\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
        var client = AxKitHttp.ForModelDownload;

        using var first = await client.GetAsync($"http://127.0.0.1:{server.Port}/model");
        using var second = await client.GetAsync($"http://127.0.0.1:{server.Port}/model");

        Assert.Equal(HttpStatusCode.Found, second.StatusCode);
        Assert.Equal(2, server.Requests.Count);
        foreach (var request in server.Requests)
        {
            var names = request.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(line => line.Split(':')[0].ToLowerInvariant()).Order(StringComparer.Ordinal);
            Assert.Equal(["host", "user-agent"], names);
            Assert.Contains($"User-Agent: AxKit/{BundleInfo.Version}\r\n", request, StringComparison.Ordinal);
        }

        Assert.Equal(Timeout.InfiniteTimeSpan, client.Timeout);
    }

    [Fact]
    public async Task The_download_client_passes_the_network_door()
    {
        using var server = new Listener("HTTP/1.1 200 OK\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
        var port = server.Port;

        var asked = ToolScope.Run(new ToolRun(ToolRunState.Unasked, "Claude", null), () => AxKitHttp.ForModelDownload.GetAsync($"http://127.0.0.1:{port}/model"));

        var refused = await Assert.ThrowsAsync<HttpRequestException>(() => asked);
        Assert.Equal(ToolDoor.Refusal(Door.Network), refused.Message);
        Assert.Equal(0, server.Count);
    }

    /// <summary>
    /// A server's certificate for 127.0.0.1 signed by an issuer made here and handed out nowhere, which names
    /// <paramref name="port"/> of the loopback as the place of its issuer's certificate, of its revocation list and of
    /// its OCSP answer. With its key, for the test's server.
    /// </summary>
    private static X509Certificate2 LeafNaming(int port)
    {
        var now = DateTimeOffset.UtcNow;
        using var issuerKey = RSA.Create(2048);
        var issuerRequest = new CertificateRequest("CN=axKit test issuer", issuerKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        issuerRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        issuerRequest.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(issuerRequest.PublicKey, false));
        using var issuer = issuerRequest.CreateSelfSigned(now.AddDays(-1), now.AddDays(30));

        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=127.0.0.1", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(names.Build());
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")], false));
        request.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(issuer, true, false));
        request.CertificateExtensions.Add(new X509AuthorityInformationAccessExtension([$"http://127.0.0.1:{port}/ocsp"], [$"http://127.0.0.1:{port}/issuer.cer"]));
        request.CertificateExtensions.Add(CertificateRevocationListBuilder.BuildCrlDistributionPointExtension([$"http://127.0.0.1:{port}/issuer.crl"]));
        using var leaf = request.Create(issuer, now.AddDays(-1), now.AddDays(7), RandomNumberGenerator.GetBytes(12));
        // Windows' TLS takes a server's key only from its key store, never from memory alone: the certificate is read
        // back with its key, which Windows keeps in a file of its own until the certificate is disposed of.
        using var inMemory = leaf.CopyWithPrivateKey(key);
        return X509CertificateLoader.LoadPkcs12(inMemory.Export(X509ContentType.Pfx), null);
    }

    /// <summary>
    /// A listener of the test's own on this computer's loopback: it counts every connection made to it, keeps each
    /// request's head and answers each with <paramref name="answer"/>.
    /// </summary>
    private sealed class Listener(string answer) : IDisposable
    {
        private readonly TcpListener _listener = Started();
        private readonly List<string> _requests = [];
        private int _count;
        private Thread? _loop;

        private static TcpListener Started()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            return listener;
        }

        public int Port
        {
            get
            {
                if (_loop is null)
                {
                    _loop = new Thread(Accept) { IsBackground = true, Name = "AxKitHttpTests listener" };
                    _loop.Start();
                }

                return ((IPEndPoint)_listener.LocalEndpoint).Port;
            }
        }

        /// <summary>The connections made to it so far.</summary>
        public int Count => Volatile.Read(ref _count);

        /// <summary>The head of each request answered so far.</summary>
        public IReadOnlyList<string> Requests
        {
            get
            {
                lock (_requests)
                {
                    return [.. _requests];
                }
            }
        }

        /// <summary>
        /// The loop, on a thread of its own and never the thread pool's: Windows waits for the listener's answer when it
        /// asks for a certificate's issuer, but only about fifteen seconds (measured 2026-12-23), and a connection is
        /// counted before it is answered, so that the count is whole by the time the asker goes on. On the thread pool, the
        /// pool busy beside every other test class with builders' runs on the computer held the count back past that wait:
        /// the asker went on uncounted and was counted later, in the middle of the test.
        /// </summary>
        private void Accept()
        {
            while (true)
            {
                TcpClient client;
                try
                {
                    client = _listener.AcceptTcpClient();
                }
                catch (Exception ex) when (ex is SocketException or ObjectDisposedException or InvalidOperationException)
                {
                    return;
                }

                Interlocked.Increment(ref _count);
                using (client)
                {
                    try
                    {
                        var stream = client.GetStream();
                        var buffer = new byte[8192];
                        var head = new StringBuilder();
                        while (!head.ToString().Contains("\r\n\r\n", StringComparison.Ordinal) && stream.Read(buffer) is var read and > 0)
                        {
                            head.Append(Encoding.ASCII.GetString(buffer, 0, read));
                        }

                        lock (_requests)
                        {
                            _requests.Add(head.ToString());
                        }

                        stream.Write(Encoding.ASCII.GetBytes(answer));
                    }
                    catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
                    {
                        // The caller went away first.
                    }
                }
            }
        }

        public void Dispose() => _listener.Stop();
    }

    /// <summary>A TLS server of the test's own on this computer's loopback, which shows <paramref name="certificate"/> alone (no issuer with it) to whoever connects.</summary>
    private sealed class TlsServer : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        public TlsServer(X509Certificate2 certificate)
        {
            // Offline: the server itself builds no chain for its certificate, so that it fetches nothing from the
            // address the certificate names and every connection counted there is the client's.
            var options = new SslServerAuthenticationOptions { ServerCertificateContext = SslStreamCertificateContext.Create(certificate, null, offline: true) };
            _listener.Start();
            _ = Task.Run(async () =>
            {
                while (true)
                {
                    TcpClient client;
                    try
                    {
                        client = await _listener.AcceptTcpClientAsync();
                    }
                    catch (Exception ex) when (ex is SocketException or ObjectDisposedException or InvalidOperationException)
                    {
                        return;
                    }

                    using (client)
                    using (var tls = new SslStream(client.GetStream()))
                    {
                        try
                        {
                            await tls.AuthenticateAsServerAsync(options);
                            _ = await tls.ReadAsync(new byte[4096]);
                        }
                        catch (Exception ex) when (ex is IOException or AuthenticationException or SocketException or ObjectDisposedException)
                        {
                            // The client refused the certificate and went away.
                        }
                    }
                }
            });
        }

        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        public void Dispose() => _listener.Stop();
    }
}
