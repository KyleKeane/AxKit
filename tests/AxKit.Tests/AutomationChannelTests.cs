namespace AxKit.Tests;

/// <summary>
/// The automation channel's pipe (docs/axKit/automation.md, "One named pipe per window"), read off its source, since
/// the channel lives only in a window of a test run: one instance for the window's life, as axKit Tools' pipe and the
/// questions' pipe keep, and a client that sends no first line within two seconds let go.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class AutomationChannelTests
{
    private static string Channel() =>
        File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AutomationChannel.cs")).ReplaceLineEndings("\n");

    private static string Member(string source, string start)
    {
        var member = source[source.IndexOf(start, StringComparison.Ordinal)..];
        return member[..member.IndexOf("\n    }\n", StringComparison.Ordinal)];
    }

    [Fact]
    public void The_pipe_keeps_one_instance_for_the_window_s_life()
    {
        var serve = Member(Channel(), "private void Serve()");
        Assert.Equal(1, serve.Split("NamedPipeServerStreamAcl.Create(").Length - 1);
        // The whole line: the name, one instance, a synchronous pipe and the user's own access list.
        Assert.Contains("pipe ??= NamedPipeServerStreamAcl.Create($\"axkit-auto-{Environment.ProcessId}\", PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0, UserPipe.Security());", serve, StringComparison.Ordinal);
        Assert.DoesNotContain("using var pipe", serve, StringComparison.Ordinal);
        // A client that leaves mid-exchange does not cost the instance: the IOException is taken before Disconnect.
        Assert.Contains("Converse(pipe);\n                    }\n                    catch (IOException)\n", serve, StringComparison.Ordinal);
        Assert.Contains("                    }\n\n                    pipe.Disconnect();", serve, StringComparison.Ordinal);
        // Only a fault of the pipe gives the instance up.
        Assert.Contains("pipe?.Dispose();\n                    pipe = null;", serve, StringComparison.Ordinal);
        // The reader and the writer of a client leave the instance open.
        var converse = Member(Channel(), "private void Converse(NamedPipeServerStream pipe)");
        Assert.Equal(2, converse.Split("leaveOpen: true").Length - 1);
    }

    [Fact]
    public void A_client_that_sends_no_first_line_in_two_seconds_is_let_go_before_any_read()
    {
        var channel = Channel();
        Assert.Contains("private const int FirstLineLimitMs = 2000;", channel, StringComparison.Ordinal);
        var converse = Member(channel, "private void Converse(NamedPipeServerStream pipe)");
        var came = converse.IndexOf("if (!FirstLineCame(pipe))", StringComparison.Ordinal);
        var firstRead = converse.IndexOf("UserPipe.ReadLine(reader)", StringComparison.Ordinal);
        Assert.True(came >= 0 && came < firstRead, "the first line is looked for before anything is read");
        // The look takes nothing and waits no longer than the limit; a line's end must be in the pipe.
        var look = Member(channel, "private static bool FirstLineCame(NamedPipeServerStream pipe)");
        Assert.Contains("PeekNamedPipe(", look, StringComparison.Ordinal);
        Assert.Contains("Array.IndexOf(waiting, (byte)'\\n', 0, count) >= 0", look, StringComparison.Ordinal);
        Assert.Contains("clock.ElapsedMilliseconds >= FirstLineLimitMs", look, StringComparison.Ordinal);
        Assert.DoesNotContain(".Read(", look, StringComparison.Ordinal);
    }

    [Fact]
    public void The_secret_is_still_proved_before_any_command_is_answered()
    {
        var converse = Member(Channel(), "private void Converse(NamedPipeServerStream pipe)");
        var proved = converse.IndexOf("if (!Proves(UserPipe.ReadLine(reader)))", StringComparison.Ordinal);
        var execute = converse.IndexOf("Execute(line)", StringComparison.Ordinal);
        Assert.True(proved >= 0 && proved < execute, "the secret is proved before a command runs");
        Assert.Contains("CryptographicOperations.FixedTimeEquals(", Channel(), StringComparison.Ordinal);
    }
}
