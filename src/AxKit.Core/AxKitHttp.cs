using System.Net.Http.Headers;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace AxKit.Core;

/// <summary>
/// The one place of axKit's own code that makes HTTP requests (docs/axKit/SPEC.md AX-11.11, B-15): <see cref="Client"/>
/// for the updater's check and downloads (AX-3) and the report sender (docs/axKit/reports.md RP-6), both to GitHub over
/// HTTPS; and axChat's (docs/axChat/SPEC.md CH-7.1, 2026-11-30), to the chat server at the address the user gave and
/// nowhere else, over HTTPS alone since batch C5 (CH-7.2): <see cref="ForChat"/>, one client a window for a server on
/// this computer or the local network, which never goes through a proxy (what the user says to a local model stays
/// off every other machine, docs/axChat/local-system.md D2), and one for a server on the internet, through the
/// system's proxy as the user's browser goes; each with axChat's own check of the server's certificate (its
/// <c>ServerTrust</c>: Windows' verdict, or the certificate the user trusted for that address), never one that takes
/// every certificate, and each refusing a request whose address is not https at the moment it is sent (C5b, L3).
/// Neither follows a redirect, so that a request never goes to an address the user did not give. Ten minutes for an
/// answer's start (a large zip; a local model reading a long conversation); each call sets its own shorter limit
/// through its cancellation. The User-Agent is "AxKit/&lt;version&gt;", and nothing else about the user travels in a
/// header but axChat's key, to its own server, when the user gave one.
/// </summary>
public static class AxKitHttp
{
    public static HttpClient Client { get; } = Create(new SocketsHttpHandler());

    /// <summary>
    /// A new client of axChat's (made once for each window and kind): for a server on this computer or the local
    /// network when <paramref name="local"/>, no proxy, else the system's proxy; no redirect; the server's certificate
    /// taken only where <paramref name="certificate"/> says so, before anything is sent (CH-7.2, batch C5).
    /// </summary>
    public static HttpClient ForChat(bool local, Func<HttpRequestMessage, X509Certificate2?, X509Chain?, SslPolicyErrors, bool> certificate) =>
        Create(new HttpsOnly(new HttpClientHandler { UseProxy = !local, AllowAutoRedirect = false, ServerCertificateCustomValidationCallback = certificate }));

    /// <summary>The words of a request axChat's client refused for its scheme (<see cref="HttpsOnly"/>).</summary>
    public const string NotHttpsWords = "its address is not https, and axChat sends nothing but over https";

    /// <summary>
    /// The last guard of axChat's client (the second look at 3923521d, L3): at the moment of a request, any whose address
    /// is not https is refused before a connection is made, whatever the code above it checked, with
    /// <see cref="NotHttpsWords"/> as the failure.
    /// </summary>
    private sealed class HttpsOnly(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            request.RequestUri is { } address && address.Scheme == Uri.UriSchemeHttps
                // Outside call, network, Chat servers: axChat's request handed on to its client's handler once its address is https (C5b, L3).
                ? base.SendAsync(request, cancellationToken)
                : Task.FromException<HttpResponseMessage>(new HttpRequestException(NotHttpsWords));

        /// <summary>The client's Send, which does not wait, guarded the same way (the second look at 28cff993, C5c, L3): until C5c it went past this guard.</summary>
        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken) =>
            request.RequestUri is { } address && address.Scheme == Uri.UriSchemeHttps
                // Outside call, network, Chat servers: axChat's request handed on to its client's handler once its address is https, by Send (C5c, L3).
                ? base.Send(request, cancellationToken)
                : throw new HttpRequestException(NotHttpsWords);
    }

    private static HttpClient Create(HttpMessageHandler handler)
    {
        // Outside call, network, GitHub, Chat servers: the HTTP clients of axKit, for the update check, the two downloads
        // and the reports, and for axChat's requests to the server the user gave; no other code makes a network request (AX-11.11).
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(10) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("AxKit", BundleInfo.Version));
        return client;
    }
}
