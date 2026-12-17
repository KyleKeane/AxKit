using System.Net;
using System.Net.Sockets;
using AxKit.Core;

namespace AxChatLocal.Core;

/// <summary>
/// The address of a chat server (SPEC.md CH-7.2; root CLAUDE.md rule 8): axChatLocal reaches this computer and the local
/// network alone, and speaks plain <c>http://</c> to this computer alone. An address is taken only when it is
/// <c>localhost</c> or an address of the local ranges (<see cref="IsLocal(IPAddress)"/>): 127.0.0.0/8, ::1,
/// 10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16, 169.254.0.0/16, fc00::/7 and 100.64.0.0/10 (the carrier range, which
/// Tailscale gives its computers). The IPv6 link-local range fe80::/10 is not among them: such an address needs its
/// zone (which network adapter), loses it on the way to the connection, and is then not reached reliably; typed in
/// numbers it is refused with words of its own (<see cref="LinkLocalWords"/>), among a name's addresses it is left
/// out, and a name left with such addresses alone is refused with the same words. A name (a <c>.local</c> name, a
/// Tailscale name, a host name) is taken only when every other address it resolves to is in those ranges; everything
/// else is refused with
/// <see cref="NotLocalWords"/>. Plain <c>http://</c> is taken only when every address of the host is this computer's
/// loopback (127.0.0.0/8, ::1, <c>localhost</c>); a server on the network needs <c>https://</c>, with a certificate
/// Windows itself trusts, and plain http to it is refused with <see cref="PlainHttpWords"/>. A name's addresses are
/// asked as each connection is made, and there alone (<see cref="AddressesFor"/>, which the window's HTTP client asks
/// as it connects). An address is always typed with its scheme: without <c>http://</c> or <c>https://</c> in front
/// it is refused with <see cref="NoSchemeWords"/>, and none is guessed. An address may have a path (a server's <c>/api</c>), never a name and password, a query or a
/// fragment. <see cref="Check"/> reads and does not resolve.
/// </summary>
public static class AddressRule
{
    /// <summary>The words of an address refused because it is not this computer or the local network; without a last full stop, as every refusal here, since the window's sentence ends them.</summary>
    public static string NotLocalWords(string host) => $"axChatLocal reaches this computer and your local network alone: {host} is not on it";

    /// <summary>The words of a plain http address refused because it is not this computer's own.</summary>
    public static string PlainHttpWords(string host) => $"axChatLocal speaks plain http to this computer alone: {host} is on your network, so it needs https";

    /// <summary>The words of an IPv6 link-local address (fe80::/10), typed in numbers or all a name resolves to.</summary>
    public const string LinkLocalWords = "A link-local address is not taken: use the server's other address";

    /// <summary>The words of a text without <c>http://</c> or <c>https://</c> in front.</summary>
    public const string NoSchemeWords = "Type the address with http:// or https:// in front, such as http://127.0.0.1:9931";

    /// <summary>The words of a text that is no address.</summary>
    private static string NoAddressWords(string typed) => $"{typed} is no address: type it as http:// or https:// and the server's name or address, such as http://127.0.0.1:9931";

    /// <summary>Whether words are one of the refusals of this rule for a host, which are said as they are.</summary>
    public static bool IsRefusal(string words, string host) => words == NotLocalWords(host) || words == PlainHttpWords(host) || words == LinkLocalWords;

    /// <summary>
    /// The address made plain (<c>http://127.0.0.1:9931</c>, a path kept without its last slash), or why it is refused,
    /// in words to say. An address written in numbers is judged here: outside the local ranges it is refused, and so
    /// is plain http to one that is not the loopback. A name is taken here and resolved when it is connected to
    /// (<see cref="AddressesFor"/>).
    /// </summary>
    public static (Uri? Address, string? Refusal) Check(string typed)
    {
        var text = typed.Trim();
        if (text.Length == 0)
        {
            return (null, "Type the server's address, such as http://127.0.0.1:9931");
        }

        if (!text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            // An address is always typed with its scheme: none is guessed.
            return (null, NoSchemeWords);
        }

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Host.Length == 0)
        {
            return (null, NoAddressWords(text));
        }

        if (uri.UserInfo.Length > 0)
        {
            return (null, "An address with a name or a password in it is not taken: type the key in the Key field");
        }

        if (uri.Query.Length > 0 || uri.Fragment.Length > 0)
        {
            return (null, "An address with a question mark or a number sign in it is not taken: type the server's address alone");
        }

        if (IPAddress.TryParse(HostName(uri.Host), out var number))
        {
            if (number.IsIPv6LinkLocal)
            {
                return (null, LinkLocalWords);
            }

            // Security rule SR-98: axChatLocal connects only to a server on this computer or the local network.
            if (!IsLocal(number))
            {
                return (null, NotLocalWords(uri.Host));
            }

            // Security rule SR-99: axChatLocal uses plain http only when every address of the host is this computer's loopback.
            if (uri.Scheme == "http" && !IsLoopback(number))
            {
                return (null, PlainHttpWords(uri.Host));
            }
        }

        var path = uri.AbsolutePath.TrimEnd('/');
        return (new Uri($"{uri.Scheme}://{uri.Authority}{path}"), null);
    }

    /// <summary>Whether an address is this computer's loopback: 127.0.0.0/8 or ::1.</summary>
    public static bool IsLoopback(IPAddress address) =>
        IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address);

    /// <summary>Whether an address is this computer or the local network: one of the ranges of this class's summary.</summary>
    public static bool IsLocal(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        var b = address.GetAddressBytes();
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254)
                || (b[0] == 100 && b[1] >= 64 && b[1] <= 127);
        }

        return (b[0] & 0xFE) == 0xFC;
    }

    /// <summary>
    /// The addresses a request to a host may connect to, or why none: the address itself for one written in numbers,
    /// the loopback for <c>localhost</c>, else what <paramref name="resolve"/> gives for the name without its IPv6
    /// link-local addresses (fe80::/10: a name of the local network often has one beside its others; it is not
    /// connected to, and is no reason to refuse the name). Refused with <see cref="LinkLocalWords"/> for a link-local
    /// address in numbers and for a name left with link-local addresses alone, with
    /// <see cref="NotLocalWords"/> when one of them is not local, and, for plain http (<paramref name="https"/>
    /// false), with <see cref="PlainHttpWords"/> when one of them is not this computer's loopback. Empty, with no
    /// refusal, when the name resolves to nothing. Pure but for <paramref name="resolve"/> (<see cref="Resolve"/> in
    /// the window, a table in the tests).
    /// </summary>
    public static (IPAddress[]? Addresses, string? Refusal) AddressesFor(string host, bool https, Func<string, IPAddress[]> resolve)
    {
        var name = HostName(host);
        IPAddress[] all = IPAddress.TryParse(name, out var number) ? [number]
            : name.Equals("localhost", StringComparison.OrdinalIgnoreCase) ? [IPAddress.Loopback, IPAddress.IPv6Loopback]
            : resolve(name);
        IPAddress[] addresses = [.. all.Where(address => !address.IsIPv6LinkLocal)];
        return all.Length > 0 && addresses.Length == 0 ? (null, LinkLocalWords)
            // Security rule SR-98: axChatLocal connects only to a server on this computer or the local network.
            : !addresses.All(IsLocal) ? (null, NotLocalWords(host))
            // Security rule SR-99: axChatLocal uses plain http only when every address of the host is this computer's loopback.
            : !https && !addresses.All(IsLoopback) ? (null, PlainHttpWords(host))
            : (addresses, null);
    }

    /// <summary>The addresses Windows resolves a name to; none when it knows none.</summary>
    public static IPAddress[] Resolve(string name)
    {
        // A run through axKit Tools the user was not asked about reaches no network (ToolDoor): no address.
        if (ToolDoor.Check(Door.Network) is not null)
        {
            return [];
        }

        try
        {
            // Outside call, network, Chat servers: the addresses of the server's name, asked of Windows' resolver as each connection is made, so that a name is taken only while every address of it is local (CH-7.2).
            return Dns.GetHostAddresses(name);
        }
        catch (Exception ex) when (ex is SocketException or ArgumentException)
        {
            return [];
        }
    }

    /// <summary>A host as a name or a number alone: no brackets of an IPv6 address, no last dot.</summary>
    private static string HostName(string host) => host.Trim('[', ']').TrimEnd('.');

    /// <summary>
    /// Whether two checked addresses name the same server (CH-2.4a): the same scheme, host, port and path, a last
    /// slash aside. A conversation goes on only with the server it was held with; another asks first.
    /// </summary>
    public static bool Same(Uri one, Uri other) =>
        string.Equals(one.AbsoluteUri.TrimEnd('/'), other.AbsoluteUri.TrimEnd('/'), StringComparison.Ordinal);

    /// <summary>
    /// The full address of an endpoint under a checked address: <c>/v1/models</c> under <c>http://127.0.0.1:9931</c>.
    /// An address that already ends in the endpoint's first part (<c>http://host/v1</c>, as some servers give it) does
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
