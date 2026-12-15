using AxChatLocal.Core;
using AxKit.TestShared;

namespace AxChatLocal.Tests;

/// <summary>
/// The Windows Firewall rule for the server axChatLocal starts (<see cref="FirewallRule"/>, SPEC.md CH-10.6): the command
/// offered, and whether the rule that command makes, by its name and the program's path, is among the rules as the
/// registry holds them. The sample rules follow the form measured on 2026-12-02 on an Allow rule, and the Block rule
/// the offered command made, measured on 2026-12-15 (tests/fixtures/chat/windows-firewall, its path made up).
/// </summary>
public sealed class FirewallRuleTests
{
    private const string Program = @"C:\llama\llama-server.exe";

    /// <summary>The rule the offered command made, as Windows Firewall keeps it, read back on 2026-12-15 (its path made up): found, and only for its own program.</summary>
    [Fact]
    public void The_measured_rule_the_command_made_is_found_for_its_program()
    {
        var measured = System.Text.Encoding.UTF8.GetString(Fixtures.Bytes(Path.Combine("chat", "windows-firewall", "rule-added.txt"))).Trim();

        Assert.True(FirewallRule.Blocks([measured], @"C:\Tools\llama\llama-server.exe"));
        Assert.False(FirewallRule.Blocks([measured], Program));
        // The fields the command set are there as the reader looks for them: the remote ranges as given, the name, the path.
        Assert.Equal(
            @"v2.33|Action=Block|Active=TRUE|Dir=Out|RA4=0.0.0.0-127.0.0.0|RA4=127.0.0.2-255.255.255.255|RA6=::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff|App=C:\Tools\llama\llama-server.exe|Name=axKit: axChatLocal's server|",
            measured);
    }

    /// <summary>
    /// Add the rule now refuses before any start (CH-10.6): in a window of a test run, live or not, and for a path that
    /// is not llama.cpp's server there, on a drive (a settings file written by hand can name any program). Its check is
    /// tested here; FirewallRule.Add itself is called by no test, since a test that called it with its check broken
    /// would bring up Windows' question.
    /// </summary>
    [Fact]
    public void Add_the_rule_now_refuses_a_test_run_and_any_program_but_the_server_there_on_a_drive()
    {
        using var temp = new TempFolder("axChatLocal");
        var folder = temp.Path;
        {
            var server = Path.Combine(folder, "llama-server.exe");
            var other = Path.Combine(folder, "svchost.exe");
            File.WriteAllBytes(server, []);
            File.WriteAllBytes(other, []);

            Assert.Null(FirewallRule.AddProblem(server, noRealClaude: false, runWindow: false));
            Assert.Null(FirewallRule.AddProblem(server.ToUpperInvariant(), noRealClaude: false, runWindow: false));
            // A run, live or not: refused whatever the path.
            Assert.Equal(FirewallRule.NotInRunWords, FirewallRule.AddProblem(server, noRealClaude: false, runWindow: true));
            Assert.Equal(FirewallRule.NotInRunWords, FirewallRule.AddProblem(server, noRealClaude: true, runWindow: false));
            Assert.Equal(FirewallRule.NotInRunWords, FirewallRule.AddProblem(@"C:\Windows\System32\svchost.exe", noRealClaude: true, runWindow: true));
            // Another program, there on a drive; a path with a variable, a share, a device path; no file there; a control character; no .exe.
            Assert.All(
                new[]
                {
                    other,
                    @"C:\Windows\System32\svchost.exe",
                    @"%SystemRoot%\System32\llama-server.exe",
                    @"\\host\share\llama-server.exe",
                    @"\\?\C:\llama\llama-server.exe",
                    Path.Combine(folder, "gone", "llama-server.exe"),
                    server.Replace("llama-server.exe", "llama\nserver.exe", StringComparison.Ordinal),
                    server + "\n",
                    Path.Combine(folder, "llama-server.cmd"),
                    string.Empty,
                },
                program => Assert.Equal(FirewallRule.NotTheServerWords, FirewallRule.AddProblem(program, noRealClaude: false, runWindow: false)));
        }
    }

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
    public void The_offered_rule_is_found_by_its_name_and_the_programs_path_in_any_case_and_field_order()
    {
        string[] rules =
        [
            @"v2.33|Action=Allow|Active=TRUE|Dir=Out|Profile=Public|App=%SystemRoot%\system32\spoolsv.exe|Svc=Spooler|Name=@FirewallAPI.dll,-36858|",
            @"v2.33|Action=Block|Active=TRUE|Dir=Out|RA4=0.0.0.0-127.0.0.0|RA4=127.0.0.2-255.255.255.255|RA6=::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff|App=c:\LLAMA\llama-server.exe|Name=axKit: axChatLocal's server|",
        ];

        Assert.True(FirewallRule.Blocks(rules, Program));
        Assert.True(FirewallRule.Blocks([@"v2.33|Name=AXKIT: axchatlocal's server|App=C:\llama\llama-server.exe|Dir=Out|Active=TRUE|Action=Block|Desc=Keeps the server off the network|"], Program));
        // A rule of another name is not the offered one: the app was never released under its earlier name, so no rule of that name was ever made.
        Assert.False(FirewallRule.Blocks([@"v2.33|Action=Block|Active=TRUE|Dir=Out|App=C:\llama\llama-server.exe|Name=axKit: axChat's server|"], Program));
    }

    [Theory]
    [InlineData(@"v2.33|Action=Allow|Active=TRUE|Dir=Out|App=C:\llama\llama-server.exe|Name=axKit: axChatLocal's server|")]
    [InlineData(@"v2.33|Action=Block|Active=FALSE|Dir=Out|App=C:\llama\llama-server.exe|Name=axKit: axChatLocal's server|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=In|App=C:\llama\llama-server.exe|Name=axKit: axChatLocal's server|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|App=C:\llama\other\llama-server.exe|Name=axKit: axChatLocal's server|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|Name=axKit: axChatLocal's server|")]
    // A rule of another name is not the offered one, whatever it blocks.
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|App=C:\llama\llama-server.exe|Name=every program|")]
    [InlineData(@"v2.33|Action=Block|Active=TRUE|Dir=Out|App=C:\llama\llama-server.exe|")]
    [InlineData("")]
    public void A_rule_that_allows_is_off_is_inbound_is_for_another_program_or_has_another_name_is_none(string rule) =>
        Assert.False(FirewallRule.Blocks([rule], Program));

    [Fact]
    public void Safety_says_a_rule_is_there_is_not_or_is_not_known_and_where_to_add_one()
    {
        Assert.Equal("Windows Firewall has an active rule that blocks outgoing traffic of llama-server.exe; it holds while Windows Firewall is on", FirewallRule.SafetyWords(true, "llama-server.exe"));
        Assert.StartsWith("Windows Firewall has no active rule that blocks outgoing traffic of llama-server.exe", FirewallRule.SafetyWords(false, "llama-server.exe"), StringComparison.Ordinal);
        Assert.Contains("is not known", FirewallRule.SafetyWords(null, "llama-server.exe"), StringComparison.Ordinal);
        Assert.All(new bool?[] { false, null }, blocked => Assert.EndsWith("Session, Block the server's traffic adds one", FirewallRule.SafetyWords(blocked, "llama-server.exe"), StringComparison.Ordinal));
    }

    /// <summary>
    /// Add the rule now hands Windows PowerShell its command as UTF-16LE in Base64 (CH-10.6): decoded, it is the module
    /// path set to Windows' own modules folder alone, then the command shown, written out here in full for a path with a
    /// space, an apostrophe, the typographic single quotes, a dollar sign, a backtick and letters outside ASCII; no part
    /// of the path passes through a command line's quoting, and inside the single quotes PowerShell expands neither $
    /// nor a backtick.
    /// </summary>
    [Theory]
    [InlineData(@"C:\Program Files\llama\llama-server.exe", @"C:\Program Files\llama\llama-server.exe")]
    [InlineData(@"C:\Tools\O'Neil's llama\llama-server.exe", @"C:\Tools\O''Neil''s llama\llama-server.exe")]
    [InlineData("C:\\Tools\\Ann\u2018s \u2019llama\u201A \u201B\\llama-server.exe", "C:\\Tools\\Ann\u2018\u2018s \u2019\u2019llama\u201A\u201A \u201B\u201B\\llama-server.exe")]
    [InlineData(@"C:\Tools\$env:TEMP\$(calc)\llama-server.exe", @"C:\Tools\$env:TEMP\$(calc)\llama-server.exe")]
    [InlineData("C:\\Tools\\back`tick``n\\llama-server.exe", "C:\\Tools\\back`tick``n\\llama-server.exe")]
    [InlineData("C:\\Werkzeuge\\L\u00F6sung \u00C6r\u00F8 \u4E2D\\llama-server.exe", "C:\\Werkzeuge\\L\u00F6sung \u00C6r\u00F8 \u4E2D\\llama-server.exe")]
    public void The_arguments_of_Add_the_rule_now_decode_to_the_module_path_and_the_command_shown(string program, string inQuotes)
    {
        const string start = "-NoProfile -NonInteractive -EncodedCommand ";
        var arguments = FirewallRule.AddArguments(program, @"C:\Windows\system32");

        Assert.StartsWith(start, arguments, StringComparison.Ordinal);
        var encoded = arguments[start.Length..];
        Assert.Matches("^[A-Za-z0-9+/]+=*$", encoded);
        Assert.Equal(
            @"$env:PSModulePath = 'C:\Windows\system32\WindowsPowerShell\v1.0\Modules'; New-NetFirewallRule -DisplayName ""axKit: axChatLocal's server"" -Direction Outbound -Action Block -Program '"
            + inQuotes
            + "' -RemoteAddress 0.0.0.0-127.0.0.0,127.0.0.2-255.255.255.255,::2-ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff",
            System.Text.Encoding.Unicode.GetString(Convert.FromBase64String(encoded)));
    }

    /// <summary>The notice says both ways in short sentences, Add the rule now first, and keeps the command last.</summary>
    [Fact]
    public void The_notice_says_both_ways_and_ends_with_the_command()
    {
        var words = FirewallRule.Words(Program);

        Assert.Contains("Add the rule now starts Windows PowerShell with administrator rights for this one command; Windows asks you for them first, unless User Account Control is turned off or axKit already runs as administrator. Then axChatLocal says whether the rule is there. ", words, StringComparison.Ordinal);
        Assert.DoesNotContain("every time", words, StringComparison.Ordinal);
        Assert.Contains("Or copy the command and run it yourself in PowerShell opened as administrator. ", words, StringComparison.Ordinal);
        Assert.True(words.IndexOf("Add the rule now", StringComparison.Ordinal) < words.IndexOf("Or copy the command", StringComparison.Ordinal));
        Assert.DoesNotContain("runs nothing", words, StringComparison.Ordinal);
        Assert.EndsWith("The command: " + FirewallRule.Command(Program), words, StringComparison.Ordinal);
    }

    /// <summary>What is said after Add the rule now: the user's no, a start Windows refused, and else what the rules say afterwards, never an exit code.</summary>
    [Fact]
    public void After_Add_the_rule_now_what_the_rules_say_is_said()
    {
        const string name = "llama-server.exe";
        // What was read, in Session, Safety's own words: the rule is there, and it holds while Windows Firewall is on.
        Assert.Equal("Added: Windows Firewall has an active rule that blocks outgoing traffic of llama-server.exe; it holds while Windows Firewall is on", FirewallRule.AddedWords(FirewallAddEnd.Ended, true, name));
        Assert.Equal("Added: " + FirewallRule.SafetyWords(true, name), FirewallRule.AddedWords(FirewallAddEnd.StillRunning, true, name));
        Assert.Equal("Not added: axChatLocal's Windows Firewall rule for llama-server.exe is not there. Session, Safety says whether a rule is there", FirewallRule.AddedWords(FirewallAddEnd.Ended, false, name));
        Assert.Equal("Not added yet: Windows PowerShell has not ended after 60 seconds. Session, Safety says whether a rule is there", FirewallRule.AddedWords(FirewallAddEnd.StillRunning, false, name));
        Assert.Equal("Whether the rule was added is not known: Windows did not let axChatLocal read its rules", FirewallRule.AddedWords(FirewallAddEnd.Ended, null, name));
        // Nothing ran: the rules are not what is said, whatever they would say.
        Assert.All(new bool?[] { true, false, null }, blocked =>
        {
            Assert.Equal("Not added: Windows was not given administrator rights", FirewallRule.AddedWords(FirewallAddEnd.Declined, blocked, name));
            Assert.Equal("Not added: Windows did not start Windows PowerShell", FirewallRule.AddedWords(FirewallAddEnd.NotStarted, blocked, name));
            Assert.Equal("Not added: nothing was started", FirewallRule.AddedWords(FirewallAddEnd.Refused, blocked, name));
        });
        Assert.Equal(TimeSpan.FromSeconds(60), FirewallRule.AddTime);
    }

    /// <summary>The other words of the rule's flow, fixed: the rule there already, a second Add, the run's guard, the start's sentence, the question after an install.</summary>
    [Fact]
    public void The_words_of_the_rules_flow_are_short_and_name_the_program_alone()
    {
        Assert.Equal("Windows Firewall already has the rule for llama-server.exe: nothing was started", FirewallRule.AlreadyWords("llama-server.exe"));
        // axKit's own rule was looked for, by its name: a rule of the user's own is not judged.
        Assert.Equal("axChatLocal's Windows Firewall rule for llama-server.exe is not there: Session, Block the server's traffic adds it", FirewallRule.NoRuleAtStartWords("llama-server.exe"));
        // Windows asks as its own settings have it: never said to ask every time.
        Assert.Equal("Adding the rule: Windows may ask you for administrator rights", FirewallRule.AskingWords);
        Assert.Equal("The rule is being added already", FirewallRule.AddingAlreadyWords);
        // The shape of the run's guard refusals (AxKit.Core's ProgramInstall.NotInRun): what was not done, then why, the variable named.
        Assert.Equal("Nothing was started: this window belongs to a test run, or carries the variable AXKIT_NO_REAL_CLAUDE, and such a window starts no program with administrator rights.", FirewallRule.NotInRunWords);
        Assert.Equal("Nothing was started: the rule is added only for llama-server.exe, there, on a drive of this computer, and the server program's path names no such file. Choose it on the page of llama.cpp", FirewallRule.NotTheServerWords);
        Assert.Equal("Block llama.cpp's server from the network?", FirewallRule.InstalledTitle);
        Assert.Equal(
            "llama.cpp is installed. A Windows Firewall rule can hold its server program, llama-server.exe, to this computer alone. Add the rule now starts Windows PowerShell with administrator rights to add it; Windows asks you for them first, unless User Account Control is turned off or axKit already runs as administrator. Session, Block the server's traffic adds it later too.",
            FirewallRule.InstalledText("llama-server.exe"));
    }

    [Fact]
    public void The_rules_of_this_computer_are_read_or_said_not_known_and_never_throw()
    {
        // Read only; a computer that does not let them be read gives null, which Safety says as "not known".
        var rules = FirewallRule.RulesNow();

        Assert.True(rules is null || rules.All(rule => rule.Contains('|')));
    }
}
