using System.Net;
using System.Net.Sockets;

namespace AxChat.Core;

/// <summary>
/// The address of a chat server, checked before anything is sent to it (SPEC.md CH-7.2; root CLAUDE.md rule 8):
/// <c>https://</c> to any server; plain <c>http://</c>, which nothing encrypts, only to this computer and the local
/// network: <c>localhost</c>, a loopback, private or link-local address (127.0.0.0/8, 10.0.0.0/8, 172.16.0.0/12,
/// 192.168.0.0/16, 169.254.0.0/16, ::1, fc00::/7, fe80::/10) and a <c>.local</c> name. So a key, a message and a
/// reply never cross the internet in the clear. An address may have a path (a service's <c>/api</c>), never a name
/// and password, a query or a fragment. Without a scheme <c>http://</c> is taken, as for <c>127.0.0.1:9931</c>.
/// Pure: the address is read, not resolved.
/// </summary>
public static class AddressRule
{
    /// <summary>The address made plain (<c>http://127.0.0.1:9931</c>, a path kept without its last slash), or why it is refused, in words to say.</summary>
    public static (Uri? Address, string? Refusal) Check(string typed)
    {
        var text = typed.Trim();
        if (text.Length == 0)
        {
            return (null, "Type the server's address, such as http://127.0.0.1:9931");
        }

        if (!text.Contains("://", StringComparison.Ordinal))
        {
            text = "http://" + text;
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Host.Length == 0)
        {
            return (null, $"{typed.Trim()} is no address: type it as http://127.0.0.1:9931 or https:// and the server's name");
        }

        if (uri.Scheme is not ("http" or "https"))
        {
            return (null, "An address starts with http:// or https://");
        }

        if (uri.UserInfo.Length > 0)
        {
            return (null, "An address with a name or a password in it is not taken: type the key in the Key field");
        }

        if (uri.Query.Length > 0 || uri.Fragment.Length > 0)
        {
            return (null, "An address with a question mark or a number sign in it is not taken: type the server's address alone");
        }

        if (uri.Scheme == "http" && !IsLocal(uri.Host))
        {
            return (null, $"Plain http is taken only for this computer and the local network, and {uri.Host} is neither: what you send would cross the internet unencrypted. Use the server's https:// address");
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
