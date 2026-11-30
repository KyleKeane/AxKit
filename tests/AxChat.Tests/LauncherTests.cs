using AxChat.Core;
using AxKit.TestShared;

namespace AxChat.Tests;

/// <summary>
/// The launcher of llama.cpp's server (<see cref="LlamaServer"/>, SPEC.md CH-10.1, CH-10.2; docs/axChat/local-system.md
/// section 4): the arguments of a start, exactly; never an option that downloads, tunnels, runs tools or an agent; the
/// option check against the help of b12810 (tests/fixtures/chat/llama-router/help.txt); the clean environment; the
/// program, the port and the key. No test starts a server.
/// </summary>
public sealed class LauncherTests
{
    private static readonly LaunchPlan Plan = new(@"C:\llama\llama-server.exe", 50123, @"C:\temp\axchat-x.key", @"C:\models", @"C:\settings\axChat-models.ini", 1);

    private static string Help() => File.ReadAllText(Path.Combine(Fixtures.Folder(), "chat", "llama-router", "help.txt"));

    [Fact]
    public void A_start_has_exactly_the_options_of_section_4()
    {
        Assert.Equal(
            ["--host", "127.0.0.1", "--port", "50123", "--api-key-file", @"C:\temp\axchat-x.key", "--cors-origins", "localhost", "--no-ui", "--offline",
             "--models-dir", @"C:\models", "--models-preset", @"C:\settings\axChat-models.ini", "--models-max", "1"],
            LlamaServer.Arguments(Plan));
    }

    [Fact]
    public void A_start_names_no_model_so_the_server_is_the_router_of_the_folder()
    {
        var arguments = LlamaServer.Arguments(Plan);

        Assert.DoesNotContain("-m", arguments);
        Assert.DoesNotContain("--model", arguments);
        Assert.DoesNotContain("--api-key", arguments);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public void No_start_ever_passes_an_option_axKit_never_passes(int modelsMax)
    {
        var arguments = LlamaServer.Arguments(Plan with { ModelsMax = modelsMax });

        Assert.DoesNotContain(arguments, LlamaServer.IsForbidden);
    }

    [Theory]
    [InlineData("-hf")]
    [InlineData("--hf-repo")]
    [InlineData("-mu")]
    [InlineData("-dr")]
    [InlineData("--connect")]
    [InlineData("--tools")]
    [InlineData("--agent")]
    [InlineData("--mcp-servers-json")]
    [InlineData("--ui-mcp-proxy")]
    [InlineData("--gpt-oss-20b-default")]
    [InlineData("--embd-gemma-default")]
    public void The_options_that_download_tunnel_or_run_tools_are_refused(string option) =>
        Assert.True(LlamaServer.IsForbidden(option));

    [Fact]
    public void Every_option_refused_is_one_the_tested_build_has()
    {
        // The list names real options: a misspelt entry would refuse nothing.
        var options = LlamaServer.HelpOptions(Help());

        Assert.All(LlamaServer.Forbidden, option => Assert.Contains(option, options));
    }

    [Fact]
    public void The_tested_build_has_every_option_a_start_passes()
    {
        Assert.Empty(LlamaServer.Missing(Help(), LlamaServer.Arguments(Plan)));
    }

    [Fact]
    public void The_help_is_read_by_its_option_lines_alone()
    {
        var options = LlamaServer.HelpOptions(Help());

        // The aliases of one line, and a line that only continues another, which mentions -hf in its text.
        Assert.Contains("--no-ui", options);
        Assert.Contains("--webui", options);
        Assert.Contains("--models-max", options);
        Assert.Contains("-hft", options);
        Assert.DoesNotContain("HOST", options);
        Assert.DoesNotContain("note:", options);
    }

    [Fact]
    public void A_build_without_an_option_is_refused_with_the_option_named()
    {
        var older = string.Join('\n', Help().Split('\n').Where(line => !line.StartsWith("--models-preset", StringComparison.Ordinal) && !line.StartsWith("--cors-origins", StringComparison.Ordinal)));

        var missing = LlamaServer.Missing(older, LlamaServer.Arguments(Plan));

        Assert.Equal(["--cors-origins", "--models-preset"], missing);
        Assert.StartsWith("This llama-server does not know the options --cors-origins, --models-preset", LlamaServer.MissingWords(missing));
    }

    [Fact]
    public void A_program_that_prints_no_help_lacks_every_option()
    {
        Assert.Equal(9, LlamaServer.Missing(string.Empty, LlamaServer.Arguments(Plan)).Count);
    }

    [Fact]
    public void The_environment_has_no_Hugging_Face_or_llama_names()
    {
        var parent = new Dictionary<string, string?>
        {
            ["PATH"] = @"C:\Windows",
            ["SystemRoot"] = @"C:\Windows",
            ["HF_TOKEN"] = "not-a-token",
            ["HF_ENDPOINT"] = "https://example.invalid",
            ["HUGGING_FACE_HUB_TOKEN"] = "not-a-token",
            ["LLAMA_ARG_HOST"] = "0.0.0.0",
            ["llama_arg_port"] = "80",
            ["LLAMA_API_KEY"] = "not-a-key",
            ["LLAMA_CACHE"] = @"C:\cache",
            ["NOTHING"] = null,
        };

        var clean = LlamaServer.Environment(parent);

        Assert.Equal(["PATH", "SystemRoot"], clean.Keys.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(@"C:\llama\llama-server.cmd")]
    [InlineData(@"C:\llama\llama-server.bat")]
    [InlineData(@"C:\llama\llama-server")]
    [InlineData("")]
    public void Only_a_program_file_is_started(string program) =>
        Assert.NotNull(LlamaServer.ProgramProblem(program));

    [Fact]
    public void A_program_that_is_not_there_is_said()
    {
        using var temp = new TempFolder("axChat");

        Assert.Equal("The server program is not there any more: Session, Choose the server program", LlamaServer.ProgramProblem(Path.Combine(temp.Path, "llama-server.exe")));
        Assert.NotNull(LlamaServer.FolderProblem(Path.Combine(temp.Path, "nothing")));
        Assert.Null(LlamaServer.FolderProblem(temp.Path));
    }

    [Fact]
    public void The_port_is_free_and_in_the_dynamic_range()
    {
        var used = Enumerable.Range(LlamaServer.FirstPort, LlamaServer.LastPort - LlamaServer.FirstPort).ToHashSet();

        Assert.Equal(LlamaServer.LastPort, LlamaServer.FreePort(used, new Random(1)));
        used.Add(LlamaServer.LastPort);
        Assert.Equal(0, LlamaServer.FreePort(used, new Random(1)));
        var any = LlamaServer.FreePort(new HashSet<int>(), new Random(2));
        Assert.InRange(any, LlamaServer.FirstPort, LlamaServer.LastPort);
    }

    [Fact]
    public void The_server_is_reached_on_this_computer_alone()
    {
        Assert.Equal("http://127.0.0.1:50123/", LlamaServer.Address(50123).AbsoluteUri);
        Assert.True(AddressRule.IsLocal(LlamaServer.Address(50123).Host));
    }

    [Fact]
    public void A_new_key_is_64_hexadecimal_letters_and_new_each_time()
    {
        var key = LlamaServer.NewKey();

        Assert.Matches("^[0-9a-f]{64}$", key);
        Assert.NotEqual(key, LlamaServer.NewKey());
    }
}
