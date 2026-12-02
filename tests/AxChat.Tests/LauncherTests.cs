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
    private static readonly LaunchPlan Plan = new(@"C:\llama\llama-server.exe", 50123, @"C:\models", @"C:\settings\axChat-models.ini", 1, @"C:\start\server-key.pem", @"C:\start\server-certificate.pem");

    private static string Help() => File.ReadAllText(Path.Combine(Fixtures.Folder(), "chat", "llama-router", "help.txt"));

    [Fact]
    public void A_start_has_exactly_the_options_of_section_4()
    {
        Assert.Equal(
            ["--host", "127.0.0.1", "--port", "50123", "--cors-origins", "localhost", "--no-ui", "--offline",
             "--models-dir", @"C:\models", "--models-preset", @"C:\settings\axChat-models.ini", "--models-max", "1",
             "--ssl-key-file", @"C:\start\server-key.pem", "--ssl-cert-file", @"C:\start\server-certificate.pem"],
            LlamaServer.Arguments(Plan));
    }

    [Fact]
    public void The_server_axChat_starts_is_reached_over_https_and_b12810_knows_both_options_of_its_certificate()
    {
        // Batch C5: https on this computer too; the option check (CH-10.2) covers the two options of the key files.
        Assert.Equal("https://127.0.0.1:50123/", LlamaServer.Address(50123).AbsoluteUri);
        var known = LlamaServer.HelpOptions(Help());
        Assert.Contains("--ssl-key-file", known);
        Assert.Contains("--ssl-cert-file", known);
    }

    [Fact]
    public void A_start_names_no_model_and_no_key_so_the_server_is_the_router_of_the_folder()
    {
        var arguments = LlamaServer.Arguments(Plan);

        Assert.DoesNotContain("-m", arguments);
        Assert.DoesNotContain("--model", arguments);
        // The second look at C2, H2 and H3: the key is in the environment, never on the command line or in a file.
        Assert.DoesNotContain("--api-key", arguments);
        Assert.DoesNotContain("--api-key-file", arguments);
        Assert.True(LlamaServer.IsForbidden("--api-key") && LlamaServer.IsForbidden("--api-key-file"));
    }

    [Theory]
    [InlineData(0, "1")]
    [InlineData(-3, "1")]
    [InlineData(1, "1")]
    [InlineData(4, "4")]
    [InlineData(40, "16")]
    public void No_start_ever_passes_an_option_axKit_never_passes_or_no_limit_of_models(int modelsMax, string passed)
    {
        // The second look at C2, L2: 0 is no limit to the router.
        var arguments = LlamaServer.Arguments(Plan with { ModelsMax = modelsMax });

        Assert.DoesNotContain(arguments, LlamaServer.IsForbidden);
        Assert.Equal(passed, arguments[arguments.ToList().IndexOf("--models-max") + 1]);
    }

    [Fact]
    public void The_working_folder_is_the_programs_own_never_the_model_folder()
    {
        // The second look at C2, H1: ggml loads a backend library from the working folder, and the model folder is
        // anyone's to fill; the help's run and the server's start are the same start (ServerProcess.StartApproved),
        // whose working folder is the folder of the path it starts from, the held program's native path.
        var start = ProgramFile.StartPath(@"\Device\HarddiskVolume3\llama\llama-server.exe");

        Assert.Equal(@"\\.\GLOBALROOT\Device\HarddiskVolume3\llama", ProgramFile.StartFolder(start));
        Assert.NotEqual(ProgramFile.StartFolder(start), Plan.ModelsFolder);
    }

    [Fact]
    public void The_tested_build_takes_its_key_from_the_environment_and_a_build_that_does_not_is_refused()
    {
        Assert.True(LlamaServer.TakesKeyFromEnvironment(Help()));
        var older = Help().Replace("(env: LLAMA_API_KEY)", string.Empty, StringComparison.Ordinal);

        Assert.False(LlamaServer.TakesKeyFromEnvironment(older));
        Assert.Contains("LLAMA_API_KEY", LlamaServer.NoKeyVariableWords, StringComparison.Ordinal);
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
        Assert.Equal(10, LlamaServer.Missing(string.Empty, LlamaServer.Arguments(Plan)).Count);
    }

    [Fact]
    public void The_environment_holds_the_allowed_names_and_the_starts_key_alone()
    {
        // The second look at C2, M1 (an allow-list, not a deny-list) and H2 (the key in LLAMA_API_KEY, which the router
        // hands to its model processes, so that they refuse a caller without it).
        var parent = new Dictionary<string, string?>
        {
            ["Path"] = @"C:\Windows",
            ["SystemRoot"] = @"C:\Windows",
            ["windir"] = @"C:\Windows",
            ["TEMP"] = @"C:\temp",
            ["PROCESSOR_ARCHITECTURE"] = "AMD64",
            ["NUMBER_OF_PROCESSORS"] = "4",
            ["HF_TOKEN"] = "not-a-token",
            ["HUGGING_FACE_HUB_TOKEN"] = "not-a-token",
            ["LLAMA_ARG_HOST"] = "0.0.0.0",
            ["LLAMA_API_KEY"] = "not-the-key",
            ["GGML_BACKEND_PATH"] = @"C:\elsewhere\planted.dll",
            ["HTTPS_PROXY"] = "http://192.0.2.1:8080",
            ["NO_PROXY"] = "*",
            ["SSL_CERT_FILE"] = @"C:\certs.pem",
            ["OMP_NUM_THREADS"] = "1",
            ["KMP_AFFINITY"] = "none",
            ["MTMD_BACKEND_DEVICE"] = "x",
            ["USERNAME"] = "someone",
            ["NOTHING"] = null,
        };

        var clean = LlamaServer.Environment(parent, "the-starts-key");

        Assert.Equal(["LLAMA_API_KEY", "NUMBER_OF_PROCESSORS", "PATH", "PROCESSOR_ARCHITECTURE", "SystemRoot", "TEMP", "windir"], clean.Keys.Order(StringComparer.OrdinalIgnoreCase));
        Assert.Equal("the-starts-key", clean[LlamaServer.KeyVariable]);
    }

    [Fact]
    public void The_path_holds_windows_own_folders_alone()
    {
        // The last look at C3c (1214d13b), M1: a folder of the parent's PATH could hand the loader a library outside the
        // approved set; the server and its help get Windows' own folders alone.
        var parent = new Dictionary<string, string?>
        {
            ["Path"] = @"C:\gpu\bin;C:\elsewhere\planted;C:\Windows\System32",
            ["SystemRoot"] = @"C:\Windows",
        };

        foreach (var clean in new[] { LlamaServer.CleanEnvironment(parent), LlamaServer.Environment(parent, "k") })
        {
            Assert.Equal(@"C:\Windows\System32;C:\Windows", clean["PATH"]);
            Assert.Single(clean.Keys, name => name.Equals("PATH", StringComparison.OrdinalIgnoreCase));
        }

        // Without SystemRoot there is no PATH at all.
        Assert.DoesNotContain("PATH", LlamaServer.CleanEnvironment(new Dictionary<string, string?> { ["Path"] = @"C:\planted" }).Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_profiles_folders_of_settings_stay_out_and_the_help_gets_no_key()
    {
        // The second look at C3, L8 (USERPROFILE stays: b12810's router does not start without it, tried by hand) and
        // L1 (the help needs no key).
        var parent = new Dictionary<string, string?>
        {
            ["APPDATA"] = @"C:\profile\AppData\Roaming",
            ["LOCALAPPDATA"] = @"C:\profile\AppData\Local",
            ["USERPROFILE"] = @"C:\profile",
            ["SystemRoot"] = @"C:\Windows",
            ["LLAMA_API_KEY"] = "not-the-key",
        };

        Assert.Equal(["PATH", "SystemRoot", "USERPROFILE"], LlamaServer.CleanEnvironment(parent).Keys.Order(StringComparer.OrdinalIgnoreCase));
        Assert.Equal(["LLAMA_API_KEY", "PATH", "SystemRoot", "USERPROFILE"], LlamaServer.Environment(parent, "k").Keys.Order(StringComparer.OrdinalIgnoreCase));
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
        Assert.Equal("https://127.0.0.1:50123/", LlamaServer.Address(50123).AbsoluteUri);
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
