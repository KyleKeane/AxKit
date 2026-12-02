using AxChatLocal.Core;

namespace AxChatLocal.Tests;

/// <summary>
/// The Windows Firewall rule for the server axChatLocal starts (<see cref="FirewallRule"/>, SPEC.md CH-10.6): the command
/// offered, and whether a rule that blocks the program's outgoing traffic is among the rules as the registry holds
/// them. The sample rules follow the form measured on 2026-12-02 on an Allow rule (src/AxChatLocal.Core/CLAUDE.md,
/// Gotchas); that computer had no Block rule, so a Block rule here is the same form with its Action changed.
/// </summary>
public sealed class FirewallRuleTests
{
    private const string Program = @"C:\llama\llama-server.exe";

    [Fact]
    public void The_command_blocks_the_programs_outbound_traffic_to_all_but_the_loopback_and_quotes_its_path()
    {
        var command = FirewallRule.Command(@"C:\Tools\O'Neil's llama\llama-server.exe");

        Assert.Equal(
            "New-NetFirewallRule -DisplayName \"axKit: axChatLocal's server\" -Direction Outbound -Action Block -Program 'C:\\Tools\\O''Neil''s llama\\llama-server.exe' -RemoteAddress 0.0.0.0-127.0.0.0,127.0.0.2-255.255.255.255,::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff",
            command);
        Assert.DoesNotContain("127.0.0.1", FirewallRule.RemoteAddresses);
        Assert.EndsWith(command, FirewallRule.Words(@"C:\Tools\O'Neil's llama\llama-server.exe"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_command_doubles_every_quote_PowerShell_ends_a_string_at()
    {
        // A folder's name with a typographic apostrophe (U+2019) and the other single quotes PowerShell takes as one.
        var path = "C:\\Tools\\Ann\u2019s \u2018llama\u201B \u201A\\llama-server.exe";
        var command = FirewallRule.Command(path);
        Assert.Contains("-Program 'C:\\Tools\\Ann\u2019\u2019s \u2018\u2018llama\u201B\u201B \u201A\u201A\\llama-server.exe'", command, StringComparison.Ordinal);
        Assert.Equal("O''Neil", FirewallRule.Quoted("O'Neil"));
    }

    [Fact]
    public void An_active_outbound_block_rule_for_the_programs_path_is_found_in_any_case_and_field_order()
    {
        string[] rules =
        [
            @"v2.33|Action=Allow|Active=TRUE|Dir=Out|Profile=Public|App=%SystemRoot%\system32\spoolsv.exe|Svc=Spooler|Name=@FirewallAPI.dll,-36858|",
            @"v2.33|Action=Block|Active=TRUE|Dir=Out|RA4=0.0.0.0-127.0.0.0|RA4=127.0.0.2-255.255.255.255|RA6=::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff|App=c:\LLAMA\llama-server.exe|Name=axKit: axChatLocal's server|",
        ];

        Assert.True(FirewallRule.Blocks(rules, Program));
        Assert.True(FirewallRule.Blocks([@"v2.33|App=C:\llama\llama-server.exe|Dir=Out|Active=TRUE|Action=Block|"], Program));
    }

    [Theory]
    [InlineData(@"v2.33|Action=Allow|Active=TRUE|Dir=Out|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=FALSE|Dir=Out|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=In|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|App=C:\llama\other\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|Name=every program|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|App=|")]
    [InlineData("")]
    public void A_rule_that_allows_is_off_is_inbound_or_is_for_another_program_is_none(string rule) =>
        Assert.False(FirewallRule.Blocks([rule], Program));

    [Theory]
    // A protocol alone, a port, a profile, a service, an interface type: the rule blocks a part of the traffic.
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|Protocol=6|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|Protocol=6|RPort=443|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|Protocol=17|LPort=53|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|Protocol=6|RPort2_10=8000-9000|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|Profile=Public|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|Profile=Domain|Profile=Private|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|App=C:\llama\llama-server.exe|Svc=Spooler|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|IFType=Wireless|App=C:\llama\llama-server.exe|")]
    // A remote address that is not the offered command's: one address, the local subnet, a keyword, or a part of the command's.
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|RA4=203.0.113.7|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|RA4=LocalSubnet|RA6=LocalSubnet|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|RA42=Ply2Renders|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|RA4=0.0.0.0-127.0.0.0|RA4=127.0.0.2-255.255.255.255|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|RA4=0.0.0.0-127.0.0.0|RA4=127.0.0.2-255.255.255.255|RA6=::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff|RA4=10.0.0.1|App=C:\llama\llama-server.exe|")]
    // A local address, a user, a package: every field this class does not know narrows.
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|LA4=192.168.1.5|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|LUAuth=O:LSD:(A;;CC;;;S-1-5-32-545)|App=C:\llama\llama-server.exe|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|App=C:\llama\llama-server.exe|Something=new|")]
    public void A_rule_that_blocks_only_a_part_of_the_programs_traffic_is_none(string rule) =>
        Assert.False(FirewallRule.Blocks([rule], Program));

    [Fact]
    public void A_rule_with_a_name_a_description_and_a_group_is_still_the_rule()
    {
        Assert.True(FirewallRule.Blocks([@"v2.33|Action=Block|Active=TRUE|Dir=Out|App=C:\llama\llama-server.exe|Name=axKit: axChatLocal's server|Desc=Keeps the server off the network|EmbedCtxt=axKit|"], Program));
        // The offered command's own remote addresses, in any order and case.
        Assert.True(FirewallRule.Blocks([@"v2.33|Action=Block|Active=TRUE|Dir=Out|RA6=::2-FFFF:ffff:ffff:ffff:ffff:ffff:ffff:ffff|RA4=127.0.0.2-255.255.255.255|RA4=0.0.0.0-127.0.0.0|App=C:\llama\llama-server.exe|"], Program));
    }

    [Fact]
    public void A_rules_path_written_with_a_variable_is_the_path_it_stands_for()
    {
        var program = Path.Combine(Environment.GetEnvironmentVariable("SystemRoot")!, "system32", "llama-server.exe");

        Assert.True(FirewallRule.Blocks([@"v2.33|Action=Block|Active=TRUE|Dir=Out|App=%SystemRoot%\system32\llama-server.exe|"], program));
        Assert.True(FirewallRule.Blocks([@"v2.33|Action=Block|Active=TRUE|Dir=Out|App=%SYSTEMROOT%\system32\llama-server.exe|"], program));
    }

    [Theory]
    [InlineData("LOCALAPPDATA")]
    [InlineData("USERPROFILE")]
    [InlineData("APPDATA")]
    [InlineData("TEMP")]
    public void A_rules_path_with_a_name_of_one_account_is_no_rule_for_the_program(string variable)
    {
        // Windows Firewall reads a rule's path outside every account: a name that only this account has stands for
        // nothing there, whatever it stands for here.
        var program = Path.Combine(Environment.GetEnvironmentVariable(variable)!, "llama", "llama-server.exe");

        Assert.False(FirewallRule.Blocks([$@"v2.33|Action=Block|Active=TRUE|Dir=Out|App=%{variable}%\llama\llama-server.exe|"], program));
    }

    [Fact]
    public void Safety_says_a_rule_is_there_is_not_or_is_not_known_and_where_to_add_one()
    {
        Assert.Equal("Windows Firewall has an active rule that blocks outgoing traffic of llama-server.exe; it holds while Windows Firewall is on", FirewallRule.SafetyWords(true, "llama-server.exe"));
        Assert.StartsWith("Windows Firewall has no active rule that blocks outgoing traffic of llama-server.exe", FirewallRule.SafetyWords(false, "llama-server.exe"), StringComparison.Ordinal);
        Assert.Contains("is not known", FirewallRule.SafetyWords(null, "llama-server.exe"), StringComparison.Ordinal);
        Assert.All(new bool?[] { false, null }, blocked => Assert.Contains("Session, Block the server's traffic", FirewallRule.SafetyWords(blocked, "llama-server.exe"), StringComparison.Ordinal));
    }

    [Fact]
    public void The_rules_of_this_computer_are_read_or_said_not_known_and_never_throw()
    {
        // Read only; a computer that does not let them be read gives null, which Safety says as "not known".
        var rules = FirewallRule.RulesNow();

        Assert.True(rules is null || rules.All(rule => rule.Contains('|')));
    }
}
