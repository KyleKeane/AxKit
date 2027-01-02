using System.Net;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;

namespace AxKit.Core;

// Security rule SR-97: axKit's own code reaches the network in four places alone.
/// <summary>
/// The one place of axKit's own code that makes HTTP requests (docs/axKit/SPEC.md AX-11.11, B-15): <see cref="Client"/>
/// for the updater's check and downloads (AX-3) and the report sender (docs/axKit/reports.md RP-6), both to GitHub over
/// HTTPS; <see cref="ForModelDownload"/> for axChatLocal's download of the model (docs/axChatLocal/SPEC.md CH-10.4a), to
/// Hugging Face over HTTPS; and axChatLocal's requests (CH-7.1), to a chat server on this computer or the local network and
/// nowhere else: <see cref="ForChat"/>, one client a window, which never goes through a proxy and connects only to
/// addresses its caller's rule takes for the request's scheme, asked as each connection is made (CH-7.2: plain http
/// to this computer alone, https to the local network). An https address is verified by Windows' own verdict. The
/// chat client follows no redirect, so that a request of axChatLocal's never goes to an address the user did not give;
/// <see cref="Client"/> follows GitHub's, which is how GitHub serves a release's files. Ten minutes for an answer's
/// start (a large zip; a local model reading a long conversation); each call sets its own shorter limit through its
/// cancellation. The User-Agent is "AxKit/&lt;version&gt;", and nothing else about the user travels in a header but
/// axChatLocal's key, to its own server, when the user gave one.
/// </summary>
public static class AxKitHttp
{
    public static HttpClient Client { get; } = Create(new SocketsHttpHandler());

    /// <summary>
    /// The client of axChatLocal's download of the model (docs/axChatLocal/SPEC.md CH-10.4a): it follows no redirect by
    /// itself (the download follows Hugging Face's by hand, to Hugging Face's hosts alone), keeps and sends no cookie,
    /// has no credentials and sends no header of authorisation, goes through no proxy, so that no environment variable is
    /// read for one, and adds no header of a trace; the bundle's User-Agent and the network's door as every client. No
    /// limit of its own on the time: the download ends itself after 60 seconds without a byte.
    /// </summary>
    public static HttpClient ForModelDownload { get; } = Create(
        // Security rule SR-129: A request of axKit's to a model server, and for a model's file, uses no proxy.
        new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, Credentials = null, PreAuthenticate = false, UseProxy = false, ActivityHeadersPropagator = null },
        Timeout.InfiniteTimeSpan);

    /// <summary>
    /// A new client of axChatLocal's (made once for each window): no proxy, no redirect, and every connection made only to
    /// the addresses <paramref name="addressesOf"/> gives at that moment for the request's host and for whether the
    /// request is https (the caller's rule: it resolves the name and throws when an address of it is not one it takes
    /// for that scheme; none is a host not found). A connection made for https is never used for plain http, nor the
    /// other way: .NET keeps them apart. No cookie is kept or sent. For an https server's certificate Windows fetches
    /// nothing (CH-7.2): a certificate names addresses of its own (its issuer's certificate, its revocation list, its
    /// OCSP answer), which Windows would otherwise ask from this process, past the caller's rule; so no missing
    /// issuer is downloaded and revocation is not asked. The verdict is still Windows' own, from the certificates
    /// the server sent and the ones this computer has: a root certificate this computer does not have yet is not
    /// fetched either.
    /// </summary>
    public static HttpClient ForChat(Func<string, bool, IPAddress[]> addressesOf) =>
        Create(new SocketsHttpHandler
        {
            // Security rule SR-129: A request of axKit's to a model server, and for a model's file, uses no proxy.
            UseProxy = false,
            AllowAutoRedirect = false,
            UseCookies = false,
            SslOptions = new SslClientAuthenticationOptions
            {
                // Both are said: a policy given here asks revocation online unless it says otherwise (.NET's default
                // for a policy of one's own), and a revocation list or an OCSP answer is fetched from an address the
                // certificate names, as its issuer is.
                CertificateChainPolicy = new X509ChainPolicy { DisableCertificateDownloads = true, RevocationMode = X509RevocationMode.NoCheck },
            },
            ConnectCallback = async (context, stop) =>
            {
                // A run through axKit Tools the user was not asked about reaches no network (ToolDoor).
                ToolDoor.Network();
                var addresses = addressesOf(context.DnsEndPoint.Host, context.InitialRequestMessage.RequestUri?.Scheme == Uri.UriSchemeHttps);
                if (addresses.Length == 0)
                {
                    throw new SocketException((int)SocketError.HostNotFound);
                }

                // Outside call, network, Chat servers: axChatLocal's connection to its server, made to the addresses its rule took for the host at this moment and to no other (CH-7.2).
                var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                try
                {
                    await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, stop).ConfigureAwait(false);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            },
        });

    private static HttpClient Create(HttpMessageHandler handler, TimeSpan? timeout = null)
    {
        // Every request of every client passes the door as it is sent (ToolDoor.Network, in NetworkDoor below): a run
        // through axKit Tools the user was not asked about reaches no network, whichever caller made the request.
        // Outside call, network, GitHub, Chat servers, Hugging Face: the HTTP clients of axKit, for the update check, the
        // two downloads and the reports, for axChatLocal's requests to its server and for its download of the model; no
        // other code makes a network request (AX-11.11).
        var client = new HttpClient(new NetworkDoor(handler)) { Timeout = timeout ?? TimeSpan.FromMinutes(10) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("AxKit", BundleInfo.Version));
        return client;
    }

    /// <summary>The network's door in every client (<see cref="ToolDoor.Network"/>): asked as each request is sent, in the flow of the code that sends it.</summary>
    private sealed class NetworkDoor(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            ToolDoor.Network();
            // Outside call, network, GitHub, Chat servers, Hugging Face: each request of the clients above, after its door, handed on to the client's own handler.
            return base.SendAsync(request, cancellationToken);
        }
    }
}
