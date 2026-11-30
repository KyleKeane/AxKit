using AxChat.Core;
using AxKit.Core;
using AxKit.TestShared;

namespace AxChat.Tests;

/// <summary>
/// The kept connections (<see cref="Connections"/>, SPEC.md CH-2.4, CH-2.5, CH-1.3) and the settings that hold them, and
/// the key of the server axChat starts (<see cref="ServerProcess"/>, CH-10.1): kept by name with the dialect, the
/// address and the model and never a key; renamed, removed, made sound from a file; the server's key kept with DPAPI and
/// handed over in a file that is removed.
/// </summary>
public sealed class ConnectionsTests : IDisposable
{
    private readonly TempFolder _temp = new("axChat");

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void A_connection_is_kept_by_the_dialects_name_and_the_host()
    {
        var kept = new List<KeptConnection>();

        var name = Connections.Keep(kept, "llama.cpp server", "http://127.0.0.1:9931", "qwen", started: false);

        Assert.Equal("llama.cpp server, 127.0.0.1", name);
        var connection = Assert.Single(kept);
        Assert.Equal(("llama.cpp server", "http://127.0.0.1:9931", "qwen", false), (connection.Dialect, connection.Address, connection.Model, connection.Started));
    }

    [Fact]
    public void The_same_server_again_keeps_its_name_and_takes_the_new_model()
    {
        var kept = new List<KeptConnection>();
        Connections.Keep(kept, "llama.cpp server", "http://127.0.0.1:9931", "qwen", started: false);
        Connections.Rename(kept, "llama.cpp server, 127.0.0.1", "Work model");

        var name = Connections.Keep(kept, "llama.cpp server", "http://127.0.0.1:9931/", "llama", started: false);

        Assert.Equal("Work model", name);
        Assert.Equal("llama", Assert.Single(kept).Model);
    }

    [Fact]
    public void Another_server_of_the_same_host_gets_a_number()
    {
        var kept = new List<KeptConnection>();
        Connections.Keep(kept, "llama.cpp server", "http://127.0.0.1:9931", "a", started: false);

        Assert.Equal("llama.cpp server, 127.0.0.1 2", Connections.Keep(kept, "llama.cpp server", "http://127.0.0.1:9932", "b", started: false));
        Assert.Equal(2, kept.Count);
    }

    [Fact]
    public void The_server_axChat_starts_is_one_connection_without_an_address()
    {
        var kept = new List<KeptConnection>();

        Assert.Equal(Connections.StartedName, Connections.Keep(kept, "llama.cpp server", "http://127.0.0.1:50123", "a", started: true));
        Assert.Equal(Connections.StartedName, Connections.Keep(kept, "llama.cpp server", "http://127.0.0.1:50999", "b", started: true));

        var connection = Assert.Single(kept);
        Assert.True(connection.Started);
        Assert.Equal(string.Empty, connection.Address);
        Assert.Equal("b", connection.Model);
    }

    [Theory]
    [InlineData("", "Type a name for the connection")]
    [InlineData("  ", "Type a name for the connection")]
    [InlineData("other", "Another connection is named other")]
    [InlineData("OTHER", "Another connection is named OTHER")]
    public void A_name_that_cannot_be_taken_is_refused_and_nothing_changes(string name, string words)
    {
        var kept = new List<KeptConnection> { new() { Name = "one", Address = "http://127.0.0.1:1" }, new() { Name = "other", Address = "http://127.0.0.1:2" } };

        Assert.Equal(words, Connections.Rename(kept, "one", name));
        Assert.Equal("one", kept[0].Name);
    }

    [Fact]
    public void A_connection_is_found_by_its_name_in_any_case_and_removed()
    {
        var kept = new List<KeptConnection> { new() { Name = "Work model", Address = "http://127.0.0.1:1" } };

        Assert.Same(kept[0], Connections.Find(kept, " work MODEL "));
        Assert.True(Connections.Remove(kept, "work model"));
        Assert.False(Connections.Remove(kept, "work model"));
        Assert.Empty(kept);
    }

    [Fact]
    public void A_settings_file_keeps_only_sound_connections()
    {
        var sound = Connections.Sound(
        [
            new KeptConnection { Name = "good", Dialect = "llama.cpp server", Address = "http://127.0.0.1:9931" },
            null,
            new KeptConnection { Name = "", Address = "http://127.0.0.1:9931" },
            new KeptConnection { Name = "GOOD", Address = "http://127.0.0.1:9932" },
            new KeptConnection { Name = "plain far", Address = "http://api.example.com" },
            new KeptConnection { Name = Connections.StartedName, Address = "http://127.0.0.1:1", Started = true },
            new KeptConnection { Name = "second started", Started = true },
        ]);

        Assert.Equal(["good", Connections.StartedName], sound.Select(connection => connection.Name));
        Assert.Equal(string.Empty, sound[1].Address);
    }

    [Fact]
    public void The_settings_keep_the_connections_and_the_server_and_never_a_key()
    {
        var path = Path.Combine(_temp.Path, "axChat.json");
        var settings = new ChatSettings { ServerProgram = @"C:\llama\llama-server.exe", ModelsFolder = @"C:\models", ChatModel = "qwen" };
        Connections.Keep(settings.Connections, "llama.cpp server", "http://127.0.0.1:9931", "qwen", started: false);
        settings.LastConnection = "llama.cpp server, 127.0.0.1";
        settings.Save(path);

        var loaded = ChatSettings.Load(path, out var error);
        var text = File.ReadAllText(path);

        Assert.Null(error);
        Assert.Equal("llama.cpp server, 127.0.0.1", loaded.LastConnection);
        Assert.Equal("qwen", Assert.Single(loaded.Connections).Model);
        Assert.Equal((@"C:\llama\llama-server.exe", @"C:\models", "qwen", 1), (loaded.ServerProgram, loaded.ModelsFolder, loaded.ChatModel, loaded.ModelsMax));
        Assert.DoesNotContain("key", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_last_connection_that_is_not_kept_is_forgotten()
    {
        var path = Path.Combine(_temp.Path, "axChat.json");
        File.WriteAllText(path, "{\"lastConnection\": \"gone\", \"modelsMax\": 99}");

        var loaded = ChatSettings.Load(path, out _);

        Assert.Equal(string.Empty, loaded.LastConnection);
        Assert.Equal(16, loaded.ModelsMax);
    }

    [Fact]
    public void The_servers_key_is_kept_protected_and_the_same_at_every_start()
    {
        var key = ServerProcess.ReadOrMakeKey(_temp.Path);

        Assert.NotNull(key);
        Assert.Equal(key, ServerProcess.ReadOrMakeKey(_temp.Path));
        var file = File.ReadAllText(Path.Combine(_temp.Path, ServerProcess.KeyFileName));
        Assert.DoesNotContain(key!, file);
        Assert.Equal(key, UserSecret.Unprotect(file.Trim()));
    }

    [Fact]
    public async Task A_program_that_ends_by_itself_is_seen_ended_and_not_as_a_stop_asked()
    {
        // whoami.exe takes none of the server's options and ends at once with an error: an end by itself, seen even
        // though nobody waited for it when it came (Ended is a task), and not a stop (the window says it, CH-10.1).
        var plan = new LaunchPlan(Path.Combine(Environment.SystemDirectory, "whoami.exe"), 50123, Path.Combine(_temp.Path, "none.key"), _temp.Path, Path.Combine(_temp.Path, "none.ini"), 1);
        var server = ServerProcess.Launch(plan, LlamaServer.Environment(Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>().Select(entry => new KeyValuePair<string, string?>((string)entry.Key, entry.Value as string))));
        await Task.Delay(500);

        var code = await server.Ended.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.NotEqual(0, code);
        Assert.False(server.StopAsked);
        Assert.True(server.HasExited);
        server.Dispose();
        Assert.True(server.StopAsked);
    }

    [Fact]
    public void The_key_is_handed_over_in_a_file_of_its_own_that_is_removed()
    {
        var file = ServerProcess.WriteKeyFile("fixture-key-not-secret", _temp.Path);

        Assert.NotNull(file);
        Assert.Equal("fixture-key-not-secret\n", File.ReadAllText(file!));
        Assert.True(ServerProcess.RemoveKeyFile(file!));
        Assert.False(File.Exists(file));
    }
}
