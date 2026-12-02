using System.Net;
using System.Net.Sockets;

namespace AxChat.Core;

/// <summary>
/// The address of a chat server, checked before anything is sent to it (SPEC.md CH-7.2; root CLAUDE.md rule 8;
/// batch C5, the maintainer's answer of 2026-12-01): <c>https://</c> alone, to every server, this computer and the
/// local network included, so that nothing of a conversation crosses any network in the clear; the server's
/// certificate is Windows' to verify or the user's to trust once (<see cref="ServerTrust"/>). Plain <c>http://</c> is
/// refused for every address, with what to do instead. An address may have a path (a service's <c>/api</c>), never a
/// name and password, a query or a fragment. Without a scheme <c>https://</c> is taken, as for
/// <c>127.0.0.1:9931</c>. <see cref="IsLocal"/> still tells this computer and the local network from the internet,
/// which decides the proxy (<c>AxKitHttp.ForChat</c>). Pure: the address is read, not resolved.
/// </summary>
public static class AddressRule
{
    /// <summary>The words of a plain <c>http://</c> address refused (C5): why, and what to do.</summary>
    public const string PlainHttpWords = "axChat speaks only https, so that nothing of a conversation crosses any network in the clear, this computer's included: type the server's https:// address, or use the server axChat starts, which speaks https (Session, Start the server)";

    /// <summary>The address made plain (<c>https://127.0.0.1:9931</c>, a path kept without its last slash), or why it is refused, in words to say.</summary>
    public static (Uri? Address, string? Refusal) Check(string typed)
    {
        var (uri, refusal) = Read(typed);
        if (uri is null)
        {
            return (null, refusal);
        }

        return uri.Scheme == "https" ? (uri, null) : (null, PlainHttpWords);
    }

    /// <summary>
    /// An address read as <see cref="Check"/> reads it, a plain <c>http://</c> one taken too: for a kept connection of
    /// an earlier version, which stays in the settings with its name and its system prompt, and whose opening says
    /// <see cref="PlainHttpWords"/> in the connection form, with its address to change.
    /// </summary>
    public static (Uri? Address, string? Refusal) Read(string typed)
    {
        var text = typed.Trim();
        if (text.Length == 0)
        {
            return (null, "Type the server's address, such as https://127.0.0.1:9931");
        }

        if (!text.Contains("://", StringComparison.Ordinal))
        {
            text = "https://" + text;
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Host.Length == 0)
        {
            return (null, $"{typed.Trim()} is no address: type it as https:// and the server's name or address, such as https://127.0.0.1:9931");
        }

        if (uri.Scheme is not ("http" or "https"))
        {
            return (null, "An address starts with https://");
        }

        if (uri.UserInfo.Length > 0)
        {
            return (null, "An address with a name or a password in it is not taken: type the key in the Key field");
        }

        if (uri.Query.Length > 0 || uri.Fragment.Length > 0)
        {
            return (null, "An address with a question mark or a number sign in it is not taken: type the server's address alone");
        }

        var path = uri.AbsolutePath.TrimEnd('/');
        return (new Uri($"{uri.Scheme}://{uri.Authority}{path}"), null);
    }

    /// <summary>Whether a host is this computer or the local network: <c>localhost</c>, a <c>.local</c> name, or an address of the ranges above.</summary>
    public static bool IsLocal(string host)
    {
        var name = host.Trim('[', ']').TrimEnd('.').ToLowerInvariant();
        if (name == "localhost" || name.EndsWith(".localhost", StringComparison.Ordinal) || name.EndsWith(".local", StringComparison.Ordinal))
        {
            return true;
        }

        if (!IPAddress.TryParse(name, out var address))
        {
            return false;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = address.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254);
        }

        var v6 = address.GetAddressBytes();
        return address.IsIPv6LinkLocal || (v6[0] & 0xFE) == 0xFC;
    }

    /// <summary>
    /// Whether two checked addresses name the same server (CH-2.4a): the same scheme, host, port and path, a last
    /// slash aside. A conversation goes on only with the server it was held with; another asks first.
    /// </summary>
    public static bool Same(Uri one, Uri other) =>
        string.Equals(one.AbsoluteUri.TrimEnd('/'), other.AbsoluteUri.TrimEnd('/'), StringComparison.Ordinal);

    /// <summary>
    /// The full address of an endpoint under a checked address: <c>/v1/models</c> under <c>http://127.0.0.1:9931</c>.
    /// An address that already ends in the endpoint's first part (<c>https://host/v1</c>, as services give it) does
    /// not get it twice.
    /// </summary>
    public static Uri Join(Uri address, string endpoint)
    {
        var path = address.AbsolutePath.TrimEnd('/');
        var slash = endpoint.IndexOf('/', 1);
        if (slash > 0 && path.EndsWith(endpoint[..slash], StringComparison.OrdinalIgnoreCase))
        {
            endpoint = endpoint[slash..];
        }

        return new Uri($"{address.Scheme}://{address.Authority}{path}{endpoint}");
    }
}
