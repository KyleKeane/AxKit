using System.Net;
using AxChat.Core;
using AxKit.TestShared;

namespace AxChat.Tests;

/// <summary>
/// The server's start (<see cref="ServerProcess"/>, SPEC.md CH-10.1, CH-10.2): how the program is started, its end
/// seen, its stop, its help read, and the check that its port listens on this computer alone. The programs are copies
/// of Windows' own under the server's name: cmd.exe, which waits on its console whatever it is given, and whoami.exe,
/// which ends at once; no server, nothing on the network.
/// </summary>
public sealed class ServerProcessTests : IDisposable
{
    private readonly TempFolder _temp = new("axChat");

    public void Dispose() => _temp.Dispose();

    /// <summary>A copy of a program of Windows' as llama-server.exe in a folder of its own.</summary>
    private string Copy(string windowsProgram)
    {
        var program = Path.Combine(_temp.Path, "llama", "llama-server.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(program)!);
        File.Copy(Path.Combine(Environment.SystemDirectory, windowsProgram), program, overwrite: true);
        return program;
    }

    private LaunchPlan Plan(string program) => new(program, 50123, _temp.Path, Path.Combine(_temp.Path, "none.ini"), 1);

    private static List<KeyValuePair<string, string?>> Parent() =>
        [.. Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>().Select(entry => new KeyValuePair<string, string?>((string)entry.Key, entry.Value as string))];

    private static Dictionary<string, string> CleanEnvironment() => LlamaServer.CleanEnvironment(Parent());

    [Fact]
    public void A_program_is_started_with_its_arguments_one_by_one_its_environment_alone_and_its_own_folder()
    {
        var environment = new Dictionary<string, string> { ["SystemRoot"] = @"C:\Windows", ["LLAMA_API_KEY"] = "fixture-key-not-secret" };

        var start = ServerProcess.StartInfo(@"C:\llama\llama-server.exe", ["--models-dir", @"C:\my models", "--offline"], environment, readOutput: false);

        // The arguments as a list, never one command line: a folder with a space stays one argument.
        Assert.Equal(["--models-dir", @"C:\my models", "--offline"], start.ArgumentList);
        Assert.Equal(string.Empty, start.Arguments);
        Assert.Equal(["LLAMA_API_KEY", "SystemRoot"], start.Environment.Keys.Order(StringComparer.Ordinal));
        // ggml loads a backend library from the working folder, and the model folder is anyone's to fill.
        Assert.Equal(@"C:\llama", start.WorkingDirectory);
        Assert.False(start.UseShellExecute);
        Assert.True(start.CreateNoWindow);
        Assert.False(start.RedirectStandardOutput || start.RedirectStandardError);
        Assert.True(ServerProcess.StartInfo(@"C:\llama\llama-server.exe", ["--help"], environment, readOutput: true) is { RedirectStandardOutput: true, RedirectStandardError: true });
    }

    [Fact]
    public async Task A_program_that_ends_by_itself_is_seen_ended_and_not_as_a_stop_asked()
    {
        // whoami.exe takes none of the server's options and ends at once with an error: an end by itself, seen even
        // though nobody waited for it when it came (Ended is a task), and not a stop (the window says it, CH-10.1).
        var server = ServerProcess.Launch(Plan(Copy("whoami.exe")), LlamaServer.Environment(Parent(), "fixture-key-not-secret"));
        await Task.Delay(500);

        var code = await server.Ended.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.NotEqual(0, code);
        Assert.False(server.StopAsked);
        Assert.True(server.HasExited);
        Assert.Equal(50123, server.Port);
        server.Dispose();
        Assert.True(server.StopAsked);
    }

    [Fact]
    public async Task A_running_server_is_ended_by_its_stop_and_that_is_a_stop_asked()
    {
        using var server = ServerProcess.Launch(Plan(Copy("cmd.exe")), LlamaServer.Environment(Parent(), "fixture-key-not-secret"));
        await Task.Delay(300);
        Assert.False(server.HasExited);

        server.Stop();
        await server.Ended.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.True(server.StopAsked);
        Assert.True(server.HasExited);
    }

    [Fact]
    public async Task The_help_is_what_the_program_printed()
    {
        // whoami.exe takes no --help and says so on its error output, which is read with its output; a copy away from
        // its message file prints a space where its words would be.
        var (help, problem) = await ServerProcess.HelpAsync(Copy("whoami.exe"), CleanEnvironment(), CancellationToken.None);

        Assert.Null(problem);
        Assert.NotNull(help);
        Assert.NotEmpty(help);
    }

    [Fact]
    public async Task A_program_that_cannot_be_started_gives_the_helps_own_words()
    {
        var (help, problem) = await ServerProcess.HelpAsync(Path.Combine(_temp.Path, "llama", "nothing.exe"), CleanEnvironment(), CancellationToken.None);

        Assert.Null(help);
        Assert.Equal(ServerProcess.HelpNotStartedWords, problem);
    }

    [Fact]
    public void A_port_listens_here_alone_only_when_every_listener_on_it_is_a_loopback_address()
    {
        IPEndPoint[] loopback = [new(IPAddress.Loopback, 50123), new(IPAddress.Any, 445), new(IPAddress.Parse("192.168.1.20"), 139)];

        Assert.True(ServerProcess.ListensHereAlone(loopback, 50123));
        Assert.True(ServerProcess.ListensHereAlone([new(IPAddress.IPv6Loopback, 50123), new(IPAddress.Loopback, 50123)], 50123));
        // Every address of this computer (0.0.0.0 or ::), or one of its network addresses, is not this computer alone.
        Assert.False(ServerProcess.ListensHereAlone([new(IPAddress.Any, 50123)], 50123));
        Assert.False(ServerProcess.ListensHereAlone([new(IPAddress.IPv6Any, 50123)], 50123));
        Assert.False(ServerProcess.ListensHereAlone([new(IPAddress.Loopback, 50123), new(IPAddress.Parse("192.168.1.20"), 50123)], 50123));
        // No listener on the port at all is no pass either.
        Assert.False(ServerProcess.ListensHereAlone(loopback, 50124));
        Assert.False(ServerProcess.ListensHereAlone([], 50123));
        Assert.NotNull(ServerProcess.ListenersNow());
    }

    [Fact]
    public void An_end_with_a_library_not_found_is_said_as_that_and_any_other_by_its_code()
    {
        Assert.Equal(ServerProcess.LibraryNotFoundWords, ServerProcess.EndWords(ServerProcess.LibraryNotFoundCode));
        Assert.Equal("code 3", ServerProcess.EndWords(3));
    }
}
