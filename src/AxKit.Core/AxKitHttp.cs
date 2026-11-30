using System.Net.Http.Headers;

namespace AxKit.Core;

/// <summary>
/// The one place of axKit's own code that makes HTTP requests (docs/axKit/SPEC.md AX-11.11, B-15): <see cref="Client"/>
/// for the updater's check and downloads (AX-3) and the report sender (docs/axKit/reports.md RP-6), both to GitHub over
/// HTTPS; and axChat's two (docs/axChat/SPEC.md CH-7.1, 2026-11-30), to the chat server at the address the user gave
/// and nowhere else: <see cref="ChatLocal"/> for a server on this computer or the local network, which never goes
/// through a proxy (what the user says to a local model stays off every other machine, docs/axChat/local-system.md
/// D2), and <see cref="ChatRemote"/> for one on the internet, through the system's proxy as the user's browser goes.
/// Neither follows a redirect, so that a request never goes to an address the user did not give. Ten minutes for an
/// answer's start (a large zip; a local model reading a long conversation); each call sets its own shorter limit
/// through its cancellation. The User-Agent is "AxKit/&lt;version&gt;", and nothing else about the user travels in a
/// header but axChat's key, to its own server, when the user gave one.
/// </summary>
public static class AxKitHttp
{
    public static HttpClient Client { get; } = Create(new SocketsHttpHandler());

    /// <summary>axChat's client for a server on this computer or the local network: no proxy, no redirect.</summary>
    public static HttpClient ChatLocal { get; } = Create(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false });

    /// <summary>axChat's client for a server on the internet, over HTTPS: the system's proxy, no redirect.</summary>
    public static HttpClient ChatRemote { get; } = Create(new SocketsHttpHandler { AllowAutoRedirect = false });

    /// <summary>axChat's client for an address: <see cref="ChatLocal"/> when <paramref name="local"/>, else <see cref="ChatRemote"/>.</summary>
    public static HttpClient ForChat(bool local) => local ? ChatLocal : ChatRemote;

    private static HttpClient Create(SocketsHttpHandler handler)
    {
        // Outside call, network, GitHub, Chat servers: the HTTP clients of axKit, for the update check, the two downloads
        // and the reports, and for axChat's requests to the server the user gave; no other code makes a network request (AX-11.11).
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(10) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("AxKit", BundleInfo.Version));
        return client;
    }
}
