using System.Net;
using AxChatLocal.Core;

namespace AxChatLocal.Tests;

/// <summary>The address rule (<see cref="AddressRule"/>, SPEC.md CH-7.2): this computer and the local network alone, by the address or by every address a name resolves to; plain http to this computer alone, https to the network.</summary>
public sealed class AddressRuleTests
{
    [Theory]
    [InlineData("http://127.0.0.1:9931", "http://127.0.0.1:9931/")]
    [InlineData("http://127.8.8.8:9931", "http://127.8.8.8:9931/")]
    [InlineData("http://localhost:8080/", "http://localhost:8080/")]
    [InlineData("  https://localhost:8080/  ", "https://localhost:8080/")]
    [InlineData("https://127.0.0.1:9931", "https://127.0.0.1:9931/")]
    [InlineData("http://[::1]:9931", "http://[::1]:9931/")]
    [InlineData("https://192.168.1.20:9931", "https://192.168.1.20:9931/")]
    [InlineData("https://10.0.0.5", "https://10.0.0.5/")]
    [InlineData("https://172.20.1.1:1234", "https://172.20.1.1:1234/")]
    [InlineData("https://169.254.3.4", "https://169.254.3.4/")]
    [InlineData("https://100.101.102.103:8080", "https://100.101.102.103:8080/")]
    [InlineData("https://[fd00::5]:9931", "https://[fd00::5]:9931/")]
    [InlineData("https://studio.local:1234", "https://studio.local:1234/")]
    [InlineData("https://box.tail1234.ts.net", "https://box.tail1234.ts.net/")]
    // A name with plain http is taken here and judged when it is connected to: it may be this computer's own.
    [InlineData("http://workstation/v1/", "http://workstation/v1")]
    public void An_address_the_rule_takes_is_made_plain(string typed, string taken)
    {
        // A name is taken here and resolved when it is connected to (AddressesFor).
        var (address, refusal) = AddressRule.Check(typed);
        Assert.Null(refusal);
        Assert.Equal(taken, address!.AbsoluteUri);
    }

    [Theory]
    [InlineData("127.0.0.1:9931")]
    [InlineData("localhost:8080")]
    [InlineData("LocalHost:8080/api/")]
    [InlineData("192.168.1.20:9931")]
    [InlineData("studio.local:1234")]
    [InlineData("box.tail1234.ts.net")]
    [InlineData("workstation:9931")]
    // Another scheme, and a scheme mistyped: never a name to look up.
    [InlineData("ftp://127.0.0.1")]
    [InlineData("http:/studio.local")]
    [InlineData("https:/studio.local:1234")]
    [InlineData("http:")]
    [InlineData("https:studio.local")]
    [InlineData("HTTP:127.0.0.1:9931")]
    [InlineData("  http:\\\\127.0.0.1:9931 ")]
    public void A_text_without_its_scheme_is_refused_with_how_to_type_it_and_no_scheme_is_guessed(string typed)
    {
        var (address, refusal) = AddressRule.Check(typed);
        Assert.Null(address);
        Assert.Equal("Type the address with http:// or https:// in front, such as http://127.0.0.1:9931", refusal);
        Assert.Equal(AddressRule.NoSchemeWords, refusal);
    }

    [Theory]
    [InlineData("http://192.168.1.20:9931", "192.168.1.20")]
    [InlineData("http://10.0.0.5", "10.0.0.5")]
    [InlineData("http://172.20.1.1:1234", "172.20.1.1")]
    [InlineData("http://169.254.3.4", "169.254.3.4")]
    [InlineData("http://100.101.102.103:8080", "100.101.102.103")]
    [InlineData("HTTP://[fd00::5]:9931", "[fd00::5]")]
    public void Plain_http_to_an_address_of_the_network_is_refused_with_what_it_needs(string typed, string host)
    {
        var (address, refusal) = AddressRule.Check(typed);
        Assert.Null(address);
        Assert.Equal($"axChatLocal speaks plain http to this computer alone: {host} is on your network, so it needs https", refusal);
        Assert.True(AddressRule.IsRefusal(refusal!, host));
    }

    [Theory]
    [InlineData("http://8.8.8.8:80", "8.8.8.8")]
    [InlineData("https://93.184.216.34", "93.184.216.34")]
    [InlineData("http://172.32.0.1", "172.32.0.1")]
    [InlineData("http://100.128.0.1", "100.128.0.1")]
    [InlineData("http://[2001:db8::1]:9931", "[2001:db8::1]")]
    [InlineData("http://0.0.0.0:9931", "0.0.0.0")]
    public void An_address_outside_the_local_ranges_is_refused_with_the_rules_words(string typed, string host)
    {
        var (address, refusal) = AddressRule.Check(typed);
        Assert.Null(address);
        Assert.Equal($"axChatLocal reaches this computer and your local network alone: {host} is not on it", refusal);
    }

    /// <summary>IPv6 link-local: it would lose its zone and not be reached reliably, so it is not taken, with https or without, and says so in words of its own.</summary>
    [Theory]
    [InlineData("https://[fe80::1]:9931")]
    [InlineData("http://[fe80::1]")]
    public void A_link_local_address_in_numbers_is_refused_with_words_of_its_own(string typed)
    {
        var (address, refusal) = AddressRule.Check(typed);
        Assert.Null(address);
        Assert.Equal("A link-local address is not taken: use the server's other address", refusal);
        Assert.True(AddressRule.IsRefusal(refusal!, "[fe80::1]"));
    }

    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("127.9.9.9", true)]
    [InlineData("::1", true)]
    [InlineData("10.255.0.1", true)]
    [InlineData("172.16.0.1", true)]
    [InlineData("172.31.255.255", true)]
    [InlineData("172.15.0.1", false)]
    [InlineData("192.168.0.1", true)]
    [InlineData("192.169.0.1", false)]
    [InlineData("169.254.0.1", true)]
    // The carrier range, which Tailscale gives its computers: 100.64.0.0 to 100.127.255.255.
    [InlineData("100.64.0.1", true)]
    [InlineData("100.127.255.255", true)]
    [InlineData("100.63.255.255", false)]
    [InlineData("fc00::1", true)]
    [InlineData("fdff::1", true)]
    [InlineData("fe80::1", false)]
    [InlineData("febf::1", false)]
    [InlineData("fec0::1", false)]
    [InlineData("::ffff:192.168.1.20", true)]
    [InlineData("::ffff:8.8.8.8", false)]
    [InlineData("1.1.1.1", false)]
    public void The_local_ranges_are_these(string address, bool local) =>
        Assert.Equal(local, AddressRule.IsLocal(IPAddress.Parse(address)));

    [Fact]
    public void A_name_is_local_only_when_every_address_it_resolves_to_is()
    {
        var table = new Dictionary<string, IPAddress[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["studio.local"] = [IPAddress.Parse("192.168.1.20"), IPAddress.Parse("fd00::5")],
            ["box.tail1234.ts.net"] = [IPAddress.Parse("100.101.102.103")],
            ["api.example.com"] = [IPAddress.Parse("93.184.216.34")],
            // A name with a link-local IPv6 address among its own, as a .local name often has: that address is left
            // out, the name is taken by its others; one with link-local addresses alone is refused with their words.
            ["printer.local"] = [IPAddress.Parse("192.168.1.30"), IPAddress.Parse("fe80::1")],
            ["link-only.local"] = [IPAddress.Parse("fe80::2")],
            // A link-local address excuses nothing: an address beyond the network beside it still refuses the name.
            ["far.example"] = [IPAddress.Parse("fe80::3"), IPAddress.Parse("93.184.216.34")],
            // One local address and one that is not: refused, whichever a connection would take.
            ["mixed.example"] = [IPAddress.Parse("10.0.0.5"), IPAddress.Parse("93.184.216.34")],
        };
        IPAddress[] Resolve(string name) => table.GetValueOrDefault(name) ?? [];

        var studio = AddressRule.AddressesFor("studio.local", https: true, Resolve);
        Assert.Null(studio.Refusal);
        Assert.Equal(table["studio.local"], studio.Addresses);
        var box = AddressRule.AddressesFor("box.tail1234.ts.net.", https: true, Resolve);
        Assert.Null(box.Refusal);
        Assert.Equal(table["box.tail1234.ts.net"], box.Addresses);
        Assert.Equal((null, AddressRule.NotLocalWords("api.example.com")), AddressRule.AddressesFor("api.example.com", https: true, Resolve));
        Assert.Equal((null, AddressRule.NotLocalWords("mixed.example")), AddressRule.AddressesFor("mixed.example", https: true, Resolve));
        var printer = AddressRule.AddressesFor("printer.local", https: true, Resolve);
        Assert.Null(printer.Refusal);
        Assert.Equal([IPAddress.Parse("192.168.1.30")], printer.Addresses);
        // Plain http to it is still refused: its address that is left is on the network.
        Assert.Equal((null, AddressRule.PlainHttpWords("printer.local")), AddressRule.AddressesFor("printer.local", https: false, Resolve));
        Assert.Equal((null, AddressRule.LinkLocalWords), AddressRule.AddressesFor("link-only.local", https: true, Resolve));
        Assert.Equal((null, AddressRule.LinkLocalWords), AddressRule.AddressesFor("link-only.local", https: false, Resolve));
        Assert.Equal((null, AddressRule.NotLocalWords("far.example")), AddressRule.AddressesFor("far.example", https: true, Resolve));
        // In numbers a link-local address is refused, as Check refuses it.
        Assert.Equal((null, AddressRule.LinkLocalWords), AddressRule.AddressesFor("[fe80::1]", https: true, Resolve));
        // Not local is the refusal for plain http too: the host is not on the network at all.
        Assert.Equal((null, AddressRule.NotLocalWords("api.example.com")), AddressRule.AddressesFor("api.example.com", https: false, Resolve));
        // A name Windows knows no address for is no refusal: the connection says it was not found.
        var none = AddressRule.AddressesFor("nothing.example", https: false, Resolve);
        Assert.Null(none.Refusal);
        Assert.Empty(none.Addresses!);
    }

    [Fact]
    public void Plain_http_is_taken_only_when_every_address_of_the_host_is_this_computers_loopback()
    {
        var table = new Dictionary<string, IPAddress[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["this-computer"] = [IPAddress.Loopback, IPAddress.IPv6Loopback, IPAddress.Parse("127.0.0.2")],
            ["studio.local"] = [IPAddress.Parse("192.168.1.20")],
            ["box.tail1234.ts.net"] = [IPAddress.Parse("100.101.102.103")],
            // The loopback and an address of the network: plain http could go over the wire, so it is refused.
            ["both"] = [IPAddress.Loopback, IPAddress.Parse("192.168.1.20")],
        };
        IPAddress[] Resolve(string name) => table.GetValueOrDefault(name) ?? [];

        var thisComputer = AddressRule.AddressesFor("this-computer", https: false, Resolve);
        Assert.Null(thisComputer.Refusal);
        Assert.Equal(table["this-computer"], thisComputer.Addresses);
        Assert.Equal([IPAddress.Loopback, IPAddress.IPv6Loopback], AddressRule.AddressesFor("localhost", https: false, Resolve).Addresses);
        Assert.Equal([IPAddress.Parse("::ffff:127.0.0.1")], AddressRule.AddressesFor("[::ffff:127.0.0.1]", https: false, Resolve).Addresses);
        foreach (var host in new[] { "studio.local", "box.tail1234.ts.net", "both", "192.168.1.20", "10.0.0.5", "[fd00::5]" })
        {
            Assert.Equal((null, $"axChatLocal speaks plain http to this computer alone: {host} is on your network, so it needs https"), AddressRule.AddressesFor(host, https: false, Resolve));
            Assert.Null(AddressRule.AddressesFor(host, https: true, Resolve).Refusal);
        }
    }

    [Fact]
    public void An_address_in_numbers_and_localhost_are_never_resolved_and_a_name_is_resolved_at_each_asking()
    {
        var asked = new List<string>();
        IPAddress[] Resolve(string name)
        {
            asked.Add(name);
            // The second answer is another address: a name that was local is no longer.
            return [IPAddress.Parse(asked.Count == 1 ? "192.168.1.20" : "93.184.216.34")];
        }

        Assert.Equal([IPAddress.Loopback], AddressRule.AddressesFor("127.0.0.1", https: false, Resolve).Addresses);
        Assert.Equal([IPAddress.IPv6Loopback], AddressRule.AddressesFor("[::1]", https: false, Resolve).Addresses);
        Assert.Equal([IPAddress.Loopback, IPAddress.IPv6Loopback], AddressRule.AddressesFor("LOCALHOST", https: false, Resolve).Addresses);
        Assert.Null(AddressRule.AddressesFor("8.8.8.8", https: true, Resolve).Addresses);
        Assert.Null(AddressRule.AddressesFor("192.168.1.20", https: false, Resolve).Addresses);
        Assert.Empty(asked);

        Assert.NotNull(AddressRule.AddressesFor("studio.local", https: true, Resolve).Addresses);
        Assert.Equal(AddressRule.NotLocalWords("studio.local"), AddressRule.AddressesFor("studio.local", https: true, Resolve).Refusal);
        Assert.Equal(["studio.local", "studio.local"], asked);
    }

    [Theory]
    [InlineData("http://", "http:// is no address: type it as http:// or https://")]
    [InlineData("http://name:word@127.0.0.1:9931", "An address with a name or a password in it is not taken")]
    [InlineData("http://127.0.0.1:9931/?key=1", "An address with a question mark or a number sign in it is not taken")]
    [InlineData("", "Type the server's address")]
    public void An_address_is_refused_with_why(string typed, string why)
    {
        var (address, refusal) = AddressRule.Check(typed);
        Assert.Null(address);
        Assert.StartsWith(why, refusal, StringComparison.Ordinal);
    }

    /// <summary>
    /// CH-7.2: the rule is asked as the connection is made, and there alone. Go on a name the rule refuses says the
    /// rule's own words, as they are, through the window's client (<see cref="AxKit.Core.AxKitHttp.ForChat"/>): no
    /// lookup of its own stands before the request, and nothing is connected to.
    /// </summary>
    [Fact]
    public async Task Go_on_a_name_the_rule_refuses_says_the_rules_words()
    {
        var asked = new List<string>();
        using var http = AxKit.Core.AxKitHttp.ForChat((host, https) =>
        {
            asked.Add(host);
            var (addresses, refusal) = AddressRule.AddressesFor(host, https, name => name == "link-only.example" ? [IPAddress.Parse("fe80::2")] : [IPAddress.Parse("93.184.216.34")]);
            return addresses ?? throw new HttpRequestException(refusal);
        });

        var far = await ChatRun.ModelsAsync(http, AddressRule.Check("https://far.example:9931").Address!, null, CancellationToken.None);
        Assert.Null(far.Models);
        Assert.Equal(AddressRule.NotLocalWords("far.example"), far.Failure);
        var linkOnly = await ChatRun.ModelsAsync(http, AddressRule.Check("https://link-only.example").Address!, null, CancellationToken.None);
        Assert.Equal(AddressRule.LinkLocalWords, linkOnly.Failure);
        Assert.Equal(["far.example", "link-only.example"], asked);
    }

    [Theory]
    [InlineData("http://127.0.0.1:9931", "/v1/models", "http://127.0.0.1:9931/v1/models")]
    [InlineData("https://studio.local/v1", "/v1/chat/completions", "https://studio.local/v1/chat/completions")]
    [InlineData("https://studio.local/api", "/v1/models", "https://studio.local/api/v1/models")]
    public void An_endpoint_joins_the_address_without_a_second_v1(string address, string endpoint, string joined) =>
        Assert.Equal(joined, AddressRule.Join(AddressRule.Check(address).Address!, endpoint).AbsoluteUri);

    [Fact]
    public void The_same_server_is_its_address_a_last_slash_aside()
    {
        Assert.True(AddressRule.Same(AddressRule.Check("http://127.0.0.1:9931").Address!, AddressRule.Check("http://127.0.0.1:9931/").Address!));
        Assert.True(AddressRule.Same(AddressRule.Check("http://LOCALHOST:9931/api").Address!, AddressRule.Check("http://localhost:9931/api/").Address!));
        Assert.False(AddressRule.Same(AddressRule.Check("http://127.0.0.1:9931").Address!, AddressRule.Check("http://127.0.0.1:9932").Address!));
        Assert.False(AddressRule.Same(AddressRule.Check("http://127.0.0.1:9931/a").Address!, AddressRule.Check("http://127.0.0.1:9931/b").Address!));
        Assert.False(AddressRule.Same(AddressRule.Check("http://127.0.0.1:9931").Address!, AddressRule.Check("https://127.0.0.1:9931").Address!));
    }
}
