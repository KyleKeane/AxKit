using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using AxChat.Core;
using AxKit.Core;
using AxKit.TestShared;

namespace AxChat.Tests;

/// <summary>
/// https to every server (SPEC.md CH-7.2, CH-10.1; batch C5): the trust of a server's certificate, Windows' verdict or
/// the fingerprint the user trusted once, through a real TLS handshake on the loopback (first trust asked, the same
/// accepted, a different refused, the pin removed); the certificate axChat makes for its own server, made and reused;
/// the start's key files, in a folder only this account may open, gone at every end; the pins sealed in the settings;
/// the firewall rule's command.
/// </summary>
public sealed class CertificateTests : IDisposable
{
    private readonly TempFolder _temp = new("axChat-certificate");

    public void Dispose() => _temp.Dispose();

    // ---- the trust, decided ----

    private const string One = "1a2b3c4d5e6f708192a3b4c5d6e7f8091a2b3c4d5e6f708192a3b4c5d6e7f809";
    private const string Other = "ffeeddccbbaa99887766554433221100ffeeddccbbaa99887766554433221100";

    [Fact]
    public void Windows_verdict_decides_without_a_pin_and_the_pin_decides_with_one()
    {
        Assert.Equal(TrustState.Verified, ServerTrust.Decide(One, null, SslPolicyErrors.None));
        Assert.Equal(TrustState.Unknown, ServerTrust.Decide(One, null, SslPolicyErrors.RemoteCertificateChainErrors));
        Assert.Equal(TrustState.Unknown, ServerTrust.Decide(One, string.Empty, SslPolicyErrors.RemoteCertificateNameMismatch));
        Assert.Equal(TrustState.Pinned, ServerTrust.Decide(One, One, SslPolicyErrors.RemoteCertificateChainErrors));
        // A pinned connection takes its pin alone, even a certificate Windows would verify.
        Assert.Equal(TrustState.Changed, ServerTrust.Decide(Other, One, SslPolicyErrors.None));
        Assert.Equal(TrustState.Changed, ServerTrust.Decide(Other, One, SslPolicyErrors.RemoteCertificateChainErrors));
    }

    [Fact]
    public void The_question_and_the_refusal_say_the_fingerprints_in_groups_and_the_list_starts_on_Do_not_trust()
    {
        var seen = new SeenCertificate(One, "CN=box", new DateTime(2026, 12, 1), new DateTime(2027, 12, 1), SslPolicyErrors.RemoteCertificateChainErrors, TrustState.Unknown, null);
        Assert.Equal("Trust this certificate for box.local?", ServerTrust.QuestionTitle("box.local"));
        Assert.Equal(["Do not trust", "Trust this certificate"], ServerTrust.Answers);
        var words = ServerTrust.QuestionWords("box.local", seen);
        Assert.Contains("1a2b 3c4d 5e6f 7081 92a3 b4c5 d6e7 f809 1a2b 3c4d 5e6f 7081 92a3 b4c5 d6e7 f809", words, StringComparison.Ordinal);
        Assert.Contains("It names CN=box, and is valid from 1 December 2026 to 1 December 2027", words, StringComparison.Ordinal);
        Assert.Contains("The list starts on Do not trust", words, StringComparison.Ordinal);
        var changed = ServerTrust.ChangedWords("box.local", seen with { Fingerprint = Other, State = TrustState.Changed, Pinned = One });
        Assert.Contains("The trusted one's fingerprint is 1a2b 3c4d", changed, StringComparison.Ordinal);
        Assert.Contains("this one's is ffee ddcc", changed, StringComparison.Ordinal);
        Assert.Contains("remove the trusted one in Session, Connections", changed, StringComparison.Ordinal);
    }

    // ---- the trust, through a real handshake ----

    [Fact]
    public async Task A_certificate_Windows_cannot_verify_stops_the_request_is_trusted_once_and_a_different_one_is_refused()
    {
        using var first = TestServer.Certificate();
        using var second = TestServer.Certificate();
        using var server = new TestServer(first);
        var trust = new ServerTrust();
        using var http = AxKitHttp.ForChat(local: true, trust.Check);
        var address = new Uri($"https://127.0.0.1:{server.Port}/v1/models");

        // First: stopped before anything is sent, the certificate noted for the question.
        await Assert.ThrowsAsync<HttpRequestException>(() => http.GetStringAsync(address));
        var seen = trust.Refused(address)!;
        Assert.Equal(TrustState.Unknown, seen.State);
        Assert.Equal(ServerTrust.Fingerprint(first), seen.Fingerprint);
        Assert.Equal(0, server.Requests);

        // Trusted: the same certificate is taken, and nothing is noted any more.
        trust.Pin(address, seen.Fingerprint);
        Assert.Equal("ok", await http.GetStringAsync(address));
        Assert.Null(trust.Refused(address));
        Assert.Equal(1, server.Requests);

        // A different certificate for the address: refused, with both fingerprints, never asked as new.
        server.Use(second);
        await Assert.ThrowsAsync<HttpRequestException>(() => http.GetStringAsync(address));
        var changed = trust.Refused(address)!;
        Assert.Equal(TrustState.Changed, changed.State);
        Assert.Equal(ServerTrust.Fingerprint(first), changed.Pinned);
        Assert.Equal(ServerTrust.Fingerprint(second), changed.Fingerprint);
        Assert.Equal(1, server.Requests);

        // The pin removed: the new one is asked about, as at the first connection.
        trust.Pin(address, null);
        await Assert.ThrowsAsync<HttpRequestException>(() => http.GetStringAsync(address));
        Assert.Equal(TrustState.Unknown, trust.Refused(address)!.State);
        Assert.Equal(1, server.Requests);
    }

    [Fact]
    public async Task A_certificate_refused_is_said_in_axChats_words_by_the_model_list()
    {
        using var certificate = TestServer.Certificate();
        using var server = new TestServer(certificate);
        var trust = new ServerTrust();
        using var http = AxKitHttp.ForChat(local: true, trust.Check);

        var answer = await ChatRun.ModelsAsync(http, new Uri($"https://127.0.0.1:{server.Port}"), null, CancellationToken.None);

        Assert.Equal($"The server at 127.0.0.1 could not be reached: {ChatErrors.CertificateNotTrusted}", answer.Failure);
        Assert.Equal(0, server.Requests);
    }

    [Fact]
    public void A_pin_is_kept_by_host_and_port_and_an_unsound_one_is_none()
    {
        var trust = new ServerTrust();
        trust.Pin(new Uri("https://Box.Local:9931/v1"), One);
        Assert.Equal(One, trust.PinOf(new Uri("https://box.local:9931/other")));
        Assert.Null(trust.PinOf(new Uri("https://box.local:9932")));
        trust.Pin(new Uri("https://box.local:9931"), "not a fingerprint");
        Assert.Null(trust.PinOf(new Uri("https://box.local:9931")));
    }

    // ---- the certificate of the server axChat starts ----

    [Fact]
    public void The_servers_certificate_is_made_for_the_loopback_alone_for_a_year_with_an_ECDSA_key()
    {
        var now = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        using var made = ServerCertificate.Make(now);

        Assert.Equal(ServerCertificate.Subject, made.Subject);
        Assert.True(made.HasPrivateKey);
        using (var key = made.GetECDsaPrivateKey())
        {
            Assert.Equal(256, key!.KeySize);
        }

        var names = made.Extensions.OfType<X509SubjectAlternativeNameExtension>().Single().EnumerateIPAddresses().ToList();
        Assert.Equal([IPAddress.Loopback, IPAddress.IPv6Loopback], names);
        Assert.Equal(now.AddDays(365).UtcDateTime, made.NotAfter.ToUniversalTime());
        Assert.True(made.NotBefore.ToUniversalTime() < now.UtcDateTime);
    }

    [Fact]
    public void The_servers_certificate_is_kept_encrypted_reused_and_made_again_near_its_end_or_when_unreadable()
    {
        var file = Path.Combine(_temp.Path, "axChat-server-certificate.key");
        var now = DateTimeOffset.UtcNow;

        using var made = ServerCertificate.LoadOrMake(file, now)!;
        var text = File.ReadAllText(file);
        Assert.DoesNotContain("PRIVATE KEY", text, StringComparison.Ordinal);
        Assert.DoesNotContain("CERTIFICATE", text, StringComparison.Ordinal);

        using (var again = ServerCertificate.LoadOrMake(file, now.AddDays(100))!)
        {
            Assert.Equal(ServerTrust.Fingerprint(made), ServerTrust.Fingerprint(again));
        }

        using (var renewed = ServerCertificate.LoadOrMake(file, now.AddDays(340))!)
        {
            Assert.NotEqual(ServerTrust.Fingerprint(made), ServerTrust.Fingerprint(renewed));
        }

        File.WriteAllText(file, "not DPAPI");
        using var replaced = ServerCertificate.LoadOrMake(file, now)!;
        Assert.True(replaced.HasPrivateKey);
    }

    [Fact]
    public void The_key_files_are_written_into_a_folder_only_this_account_may_open_and_removed_whole()
    {
        using var certificate = ServerCertificate.Make(DateTimeOffset.UtcNow);
        var parent = Path.Combine(_temp.Path, "axChat-server-start");
        var files = ServerKeyFiles.Write(certificate, parent);

        var key = File.ReadAllText(files.KeyFile);
        Assert.Equal("PRIVATE KEY", key[PemEncoding.Find(key).Label]);
        var written = File.ReadAllText(files.CertificateFile);
        Assert.Equal("CERTIFICATE", written[PemEncoding.Find(written).Label]);
        using (var read = X509Certificate2.CreateFromPemFile(files.CertificateFile, files.KeyFile))
        {
            Assert.Equal(ServerTrust.Fingerprint(certificate), ServerTrust.Fingerprint(read));
        }

        var security = new DirectoryInfo(files.Folder).GetAccessControl();
        Assert.True(security.AreAccessRulesProtected);
        var rules = security.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToList();
        Assert.All(rules, rule => Assert.Equal(WindowsIdentity.GetCurrent().User, rule.IdentityReference));

        files.Dispose();
        Assert.True(files.Gone);
        files.Dispose();
        Assert.True(files.Gone);
    }

    [Fact]
    public void A_key_file_write_that_fails_half_way_leaves_nothing_and_a_start_sweeps_what_an_earlier_one_left()
    {
        using var certificate = ServerCertificate.Make(DateTimeOffset.UtcNow);
        var blocked = Path.Combine(_temp.Path, "a file, not a folder");
        File.WriteAllText(blocked, "x");
        Assert.ThrowsAny<IOException>(() => ServerKeyFiles.Write(certificate, blocked));

        var parent = Path.Combine(_temp.Path, "axChat-server-start");
        var left = ServerKeyFiles.Write(certificate, parent);
        var kept = ServerKeyFiles.Write(certificate, parent);
        ServerKeyFiles.Sweep(parent, keep: kept.Folder);
        Assert.True(left.Gone);
        Assert.False(kept.Gone);
        kept.Dispose();
        Assert.Empty(Directory.GetDirectories(parent));
    }

    // ---- the pins in the settings, sealed ----

    [Fact]
    public void A_trusted_certificate_is_kept_with_its_connection_and_sealed()
    {
        var path = Path.Combine(_temp.Path, "axChat.json");
        var settings = new ChatSettings();
        Connections.Keep(settings.Connections, "llama.cpp server", "https://box.local:9931", "m", started: false, certificate: One);
        settings.Save(path);

        Assert.Equal(One, ChatSettings.Load(path, out var error).Connections.Single().Certificate);
        Assert.Null(error);

        // Another program writes another pin into the file: the seal does not check, no pin is used, and that is said.
        File.WriteAllText(path, File.ReadAllText(path).Replace(One, Other, StringComparison.Ordinal));
        var loaded = ChatSettings.Load(path, out error);
        Assert.Equal(string.Empty, loaded.Connections.Single().Certificate);
        Assert.Contains("changed outside axKit and", error, StringComparison.Ordinal);
    }

    [Fact]
    public void The_server_axChat_starts_and_an_unsound_fingerprint_keep_no_pin()
    {
        var kept = new List<KeptConnection>();
        Connections.Keep(kept, "llama.cpp server", string.Empty, "m", started: true, certificate: One);
        Connections.Keep(kept, "llama.cpp server", "https://box.local:9931", "m", started: false, certificate: "nonsense");
        Assert.All(kept, connection => Assert.Equal(string.Empty, connection.Certificate));
    }

    // ---- the firewall rule, offered ----

    [Fact]
    public void The_firewall_rule_blocks_the_programs_outbound_traffic_to_all_but_the_loopback_and_quotes_its_path()
    {
        var command = FirewallRule.Command(@"C:\Tools\O'Neil's llama\llama-server.exe");
        Assert.Equal(
            "New-NetFirewallRule -DisplayName \"axKit: axChat's server\" -Direction Outbound -Action Block -Program 'C:\\Tools\\O''Neil''s llama\\llama-server.exe' -RemoteAddress 0.0.0.0-127.0.0.0,127.0.0.2-255.255.255.255,::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff",
            command);
        Assert.DoesNotContain("127.0.0.1", FirewallRule.RemoteAddresses);
        Assert.EndsWith(command, FirewallRule.Words(@"C:\Tools\O'Neil's llama\llama-server.exe"), StringComparison.Ordinal);
    }

    /// <summary>A TLS server on the loopback with a certificate of its own that answers every request "ok"; its certificate can be changed.</summary>
    private sealed class TestServer : IDisposable
    {
        private readonly TcpListener _listener;
        private volatile X509Certificate2 _certificate;
        private int _requests;

        public TestServer(X509Certificate2 certificate)
        {
            _certificate = certificate;
            // Outside call, network, 127.0.0.1: a test's TLS server on the loopback alone.
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            _ = Task.Run(Accept);
        }

        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        public int Requests => _requests;

        public void Use(X509Certificate2 certificate) => _certificate = certificate;

        public static X509Certificate2 Certificate()
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var request = new CertificateRequest("CN=test server", key, HashAlgorithmName.SHA256);
            var names = new SubjectAlternativeNameBuilder();
            names.AddIpAddress(IPAddress.Loopback);
            request.CertificateExtensions.Add(names.Build());
            using var made = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddDays(1));
            return X509CertificateLoader.LoadPkcs12(made.Export(X509ContentType.Pfx), null);
        }

        public void Dispose() => _listener.Stop();

        private async Task Accept()
        {
            while (true)
            {
                TcpClient client;
                try
                {
                    client = await _listener.AcceptTcpClientAsync();
                }
                catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
                {
                    return;
                }

                _ = Task.Run(async () =>
                {
                    using (client)
                    {
                        try
                        {
                            await using var tls = new SslStream(client.GetStream());
                            await tls.AuthenticateAsServerAsync(_certificate);
                            var buffer = new byte[4096];
                            _ = await tls.ReadAsync(buffer);
                            Interlocked.Increment(ref _requests);
                            await tls.WriteAsync("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\nok"u8.ToArray());
                        }
                        catch (Exception ex) when (ex is IOException or System.Security.Authentication.AuthenticationException or ObjectDisposedException)
                        {
                            // The client refused the certificate: no request came.
                        }
                    }
                });
            }
        }
    }
}
