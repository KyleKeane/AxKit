using AxChat.Core;

namespace AxChat.Tests;

/// <summary>The address rule (<see cref="AddressRule"/>, SPEC.md CH-7.2): plain http only for this computer and the local network.</summary>
public sealed class AddressRuleTests
{
    [Theory]
    [InlineData("http://127.0.0.1:9931", "http://127.0.0.1:9931/")]
    [InlineData("127.0.0.1:9931", "http://127.0.0.1:9931/")]
    [InlineData("  http://localhost:8080/  ", "http://localhost:8080/")]
    [InlineData("http://192.168.1.20:9931", "http://192.168.1.20:9931/")]
    [InlineData("http://10.0.0.5", "http://10.0.0.5/")]
    [InlineData("http://172.20.1.1:1234", "http://172.20.1.1:1234/")]
    [InlineData("http://169.254.3.4", "http://169.254.3.4/")]
    [InlineData("http://[::1]:9931", "http://[::1]:9931/")]
    [InlineData("http://[fd00::5]:9931", "http://[fd00::5]:9931/")]
    [InlineData("http://[fe80::1]", "http://[fe80::1]/")]
    [InlineData("http://studio.local:1234", "http://studio.local:1234/")]
    [InlineData("https://api.example.com/v1/", "https://api.example.com/v1")]
    [InlineData("https://openrouter.example/api", "https://openrouter.example/api")]
    public void An_address_is_taken_and_made_plain(string typed, string taken)
    {
        var (address, refusal) = AddressRule.Check(typed);
        Assert.Null(refusal);
        Assert.Equal(taken, address!.AbsoluteUri);
    }

    [Theory]
    [InlineData("http://api.example.com", "Plain http is taken only for this computer and the local network")]
    [InlineData("http://8.8.8.8:80", "Plain http is taken only for this computer and the local network")]
    [InlineData("http://172.32.0.1", "Plain http is taken only for this computer and the local network")]
    [InlineData("http://[2001:db8::1]", "Plain http is taken only for this computer and the local network")]
    [InlineData("http://server", "Plain http is taken only for this computer and the local network")]
    [InlineData("ftp://127.0.0.1", "An address starts with http:// or https://")]
    [InlineData("http://name:word@127.0.0.1:9931", "An address with a name or a password in it is not taken")]
    [InlineData("http://127.0.0.1:9931/?key=1", "An address with a question mark or a number sign in it is not taken")]
    [InlineData("", "Type the server's address")]
    public void An_address_is_refused_with_why(string typed, string why)
    {
        var (address, refusal) = AddressRule.Check(typed);
        Assert.Null(address);
        Assert.StartsWith(why, refusal, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("http://127.0.0.1:9931", "/v1/models", "http://127.0.0.1:9931/v1/models")]
    [InlineData("https://api.example.com/v1", "/v1/chat/completions", "https://api.example.com/v1/chat/completions")]
    [InlineData("https://api.example.com/api", "/v1/models", "https://api.example.com/api/v1/models")]
    public void An_endpoint_joins_the_address_without_a_second_v1(string address, string endpoint, string joined) =>
        Assert.Equal(joined, AddressRule.Join(AddressRule.Check(address).Address!, endpoint).AbsoluteUri);
}
