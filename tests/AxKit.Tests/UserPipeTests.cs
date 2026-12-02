using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The pipes of axKit's own (security audit S-11, S-56; the second look at d439333f, M1): a pipe is connected to only
/// when this user owns it, a line is read whole up to its cap and refused past it, and every client of an axKit pipe
/// connects through the one place.
/// </summary>
public sealed class UserPipeTests
{
    [Fact]
    public void A_line_is_read_whole_and_a_longer_one_refused()
    {
        using var reader = new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes("hello\r\n" + new string('x', 70_000) + "\nafter\n")));
        Assert.Equal("hello", UserPipe.ReadLine(reader));
        Assert.Null(UserPipe.ReadLine(reader));
    }

    [Fact]
    public void The_last_line_without_an_end_comes_back_and_then_nothing()
    {
        using var reader = new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes("one")));
        Assert.Equal("one", UserPipe.ReadLine(reader));
        Assert.Null(UserPipe.ReadLine(reader));
    }

    [Fact]
    public void A_line_is_held_to_the_cap_its_reader_gives()
    {
        // A window's answer to the broker has a cap of its own: a line of exactly the cap is read, one longer ends the exchange.
        using var within = new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes(new string('x', 100) + "\n")));
        Assert.Equal(100, UserPipe.ReadLine(within, 100)?.Length);
        using var past = new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes(new string('x', 101) + "\n")));
        Assert.Null(UserPipe.ReadLine(past, 100));
    }

    /// <summary>
    /// M1: a pipe of the right name is used only when this user owns it. The owner compared is a seam, since a pipe
    /// of another Windows account cannot be staged in a test: the window's own pipe, made as every axKit pipe is, is
    /// given when this user is asked for and is not given, with nothing written to it, when another identity is.
    /// </summary>
    [Theory]
    [InlineData(PipeDirection.InOut, PipeDirection.InOut)]
    [InlineData(PipeDirection.In, PipeDirection.Out)]
    public async Task A_pipe_is_given_only_when_the_owner_asked_for_owns_it(PipeDirection served, PipeDirection connected)
    {
        var name = "AxKit-test-" + Guid.NewGuid().ToString("N");
        using var server = NamedPipeServerStreamAcl.Create(name, served, 2, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, UserPipe.Security());

        var first = server.WaitForConnectionAsync();
        using (var own = UserPipe.Connect(name, connected, 2000))
        {
            Assert.NotNull(own);
            await first.WaitAsync(TimeSpan.FromSeconds(5));
            // The read first, on a thread of its own: a pipe made without a buffer, as axKit's are, holds a write until it is read.
            var read = Task.Run(server.ReadByte);
            own.WriteByte(7);
            Assert.Equal(7, await read.WaitAsync(TimeSpan.FromSeconds(5)));
        }

        server.Disconnect();
        var second = server.WaitForConnectionAsync();
        var other = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        Assert.NotEqual(other, UserPipe.User());
        Assert.Null(UserPipe.Connect(name, connected, 2000, other));
        // The connection was made and let go: nothing of a request reached the pipe.
        await second.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(-1, await Task.Run(server.ReadByte).WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void A_pipe_that_is_not_there_is_no_pipe_in_time()
    {
        Assert.Throws<TimeoutException>(() => UserPipe.Connect("AxKit-test-" + Guid.NewGuid().ToString("N"), PipeDirection.InOut, 50));
    }

    /// <summary>
    /// The class of M1, closed: no file of <c>src</c> makes a pipe's client end itself. Every client is
    /// <see cref="UserPipe.Connect(string, PipeDirection, int)"/>, which asks the owner, but the test runner's, which
    /// holds the same comparison through .NET's <see cref="PipeOptions.CurrentUserOnly"/>.
    /// </summary>
    [Fact]
    public void Every_client_of_a_pipe_connects_through_the_one_place()
    {
        var root = SourceTexts.RepositoryRoot();
        var allowed = new[] { "src/AxKit.Core/UserPipe.cs", "src/AxAutomate.Core/Window.cs" };
        var offenders = new List<string>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal) || allowed.Contains(relative))
            {
                continue;
            }

            if (Regex.IsMatch(File.ReadAllText(file), @"new\s+NamedPipeClientStream\s*\("))
            {
                offenders.Add(relative);
            }
        }

        Assert.True(offenders.Count == 0, "A pipe is connected to outside UserPipe.Connect, which gives it only when this user owns it: " + string.Join("; ", offenders));
        Assert.Contains("PipeOptions.CurrentUserOnly", File.ReadAllText(Path.Combine(root, "src", "AxAutomate.Core", "Window.cs")), StringComparison.Ordinal);
    }
}
