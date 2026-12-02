using AxChat.Core;

namespace AxChat.Tests;

/// <summary>The address rule (<see cref="AddressRule"/>, SPEC.md CH-7.2; batch C5): https alone, to every server, this computer's and the local network's included.</summary>
public sealed class AddressRuleTests
{
    [Theory]
    [InlineData("https://127.0.0.1:9931", "https://127.0.0.1:9931/")]
    [InlineData("127.0.0.1:9931", "https://127.0.0.1:9931/")]
    [InlineData("  https://localhost:8080/  ", "https://localhost:8080/")]
    [InlineData("https://192.168.1.20:9931", "https://192.168.1.20:9931/")]
    [InlineData("https://[::1]:9931", "https://[::1]:9931/")]
    [InlineData("https://studio.local:1234", "https://studio.local:1234/")]
    [InlineData("https://box.tail1234.ts.net", "https://box.tail1234.ts.net/")]
    [InlineData("https://api.example.com/v1/", "https://api.example.com/v1")]
    [InlineData("https://openrouter.example/api", "https://openrouter.example/api")]
    public void An_address_is_taken_and_made_plain(string typed, string taken)
    {
        var (address, refusal) = AddressRule.Check(typed);
        Assert.Null(refusal);
        Assert.Equal(taken, address!.AbsoluteUri);
    }

    [Theory]
    [InlineData("http://127.0.0.1:9931")]
    [InlineData("http://localhost:8080")]
    [InlineData("http://[::1]:9931")]
    [InlineData("http://192.168.1.20:9931")]
    [InlineData("http://10.0.0.5")]
    [InlineData("http://172.20.1.1:1234")]
    [InlineData("http://169.254.3.4")]
    [InlineData("http://[fd00::5]:9931")]
    [InlineData("http://[fe80::1]")]
    [InlineData("http://studio.local:1234")]
    [InlineData("http://api.example.com")]
    [InlineData("http://8.8.8.8:80")]
    [InlineData("HTTP://server")]
    public void Plain_http_is_refused_for_every_address_with_why_and_what_to_do(string typed)
    {
        // C5: this computer and the local network included; the words say why and point to https and axChat's own server.
        var (address, refusal) = AddressRule.Check(typed);
        Assert.Null(address);
        Assert.Equal(AddressRule.PlainHttpWords, refusal);
        Assert.Contains("this computer's included", refusal, StringComparison.Ordinal);
        Assert.Contains("https://", refusal, StringComparison.Ordinal);
        Assert.Contains("Session, Start the server", refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void A_kept_plain_http_address_still_reads_so_that_its_connection_is_kept_and_refused_with_why()
    {
        // A connection of an earlier version keeps its name and system prompt; its opening says PlainHttpWords.
        Assert.Equal("http://127.0.0.1:9931/", AddressRule.Read("http://127.0.0.1:9931").Address!.AbsoluteUri);
        Assert.Null(AddressRule.Read("ftp://127.0.0.1").Address);
    }

    [Theory]
    [InlineData("ftp://127.0.0.1", "An address starts with https://")]
    [InlineData("https://name:word@127.0.0.1:9931", "An address with a name or a password in it is not taken")]
    [InlineData("https://127.0.0.1:9931/?key=1", "An address with a question mark or a number sign in it is not taken")]
    [InlineData("", "Type the server's address")]
    public void An_address_is_refused_with_why(string typed, string why)
    {
        var (address, refusal) = AddressRule.Check(typed);
        Assert.Null(address);
        Assert.StartsWith(why, refusal, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://127.0.0.1:9931", "/v1/models", "https://127.0.0.1:9931/v1/models")]
    [InlineData("https://api.example.com/v1", "/v1/chat/completions", "https://api.example.com/v1/chat/completions")]
    [InlineData("https://api.example.com/api", "/v1/models", "https://api.example.com/api/v1/models")]
    public void An_endpoint_joins_the_address_without_a_second_v1(string address, string endpoint, string joined) =>
        Assert.Equal(joined, AddressRule.Join(AddressRule.Check(address).Address!, endpoint).AbsoluteUri);
}
