using AxChatLocal.Core;
using AxKit.Core;
using AxKit.TestShared;

namespace AxChatLocal.Tests;

/// <summary>
/// The kept connections (<see cref="Connections"/>, SPEC.md CH-2.4, CH-2.5, CH-1.3) and the settings that hold them:
/// kept by name with the dialect, the address and the model and never a key; renamed, removed, made sound from a
/// file; the system prompt encrypted in the settings file.
/// </summary>
public sealed class ConnectionsTests : IDisposable
{
    private readonly TempFolder _temp = new("axChatLocal");

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void A_connection_is_kept_by_the_dialects_name_and_the_host()
    {
        var kept = new List<KeptConnection>();

        var name = Connections.Keep(kept, "llama.cpp server", "https://127.0.0.1:9931", "qwen", started: false);

        Assert.Equal("llama.cpp server, 127.0.0.1", name);
        var connection = Assert.Single(kept);
        Assert.Equal(("llama.cpp server", "https://127.0.0.1:9931", "qwen", false), (connection.Dialect, connection.Address, connection.Model, connection.Started));
    }

    [Fact]
    public void The_same_server_again_keeps_its_name_and_takes_the_new_model()
    {
        var kept = new List<KeptConnection>();
        Connections.Keep(kept, "llama.cpp server", "https://127.0.0.1:9931", "qwen", started: false);
        Connections.Rename(kept, "llama.cpp server, 127.0.0.1", "Work model");

        var name = Connections.Keep(kept, "llama.cpp server", "https://127.0.0.1:9931/", "llama", started: false);

        Assert.Equal("Work model", name);
        Assert.Equal("llama", Assert.Single(kept).Model);
    }

    [Fact]
    public void Another_server_of_the_same_host_gets_a_number()
    {
        var kept = new List<KeptConnection>();
        Connections.Keep(kept, "llama.cpp server", "https://127.0.0.1:9931", "a", started: false);

        Assert.Equal("llama.cpp server, 127.0.0.1 2", Connections.Keep(kept, "llama.cpp server", "https://127.0.0.1:9932", "b", started: false));
        Assert.Equal(2, kept.Count);
    }

    [Fact]
    public void The_server_axChatLocal_starts_is_one_connection_without_an_address()
    {
        var kept = new List<KeptConnection>();

        Assert.Equal(Connections.StartedName, Connections.Keep(kept, "llama.cpp server", "https://127.0.0.1:50123", "a", started: true));
        Assert.Equal(Connections.StartedName, Connections.Keep(kept, "llama.cpp server", "https://127.0.0.1:50999", "b", started: true));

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
        var kept = new List<KeptConnection> { new() { Name = "one", Address = "https://127.0.0.1:1" }, new() { Name = "other", Address = "https://127.0.0.1:2" } };

        Assert.Equal(words, Connections.Rename(kept, "one", name));
        Assert.Equal("one", kept[0].Name);
    }

    [Fact]
    public void A_connection_is_found_by_its_name_in_any_case_and_removed()
    {
        var kept = new List<KeptConnection> { new() { Name = "Work model", Address = "https://127.0.0.1:1" } };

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
            new KeptConnection { Name = "good", Dialect = "llama.cpp server", Address = "https://127.0.0.1:9931" },
            null,
            new KeptConnection { Name = "", Address = "https://127.0.0.1:9931" },
            new KeptConnection { Name = "GOOD", Address = "https://127.0.0.1:9932" },
            new KeptConnection { Name = "no address", Address = "ftp://127.0.0.1" },
            // An address in numbers outside the local network is one the form would refuse.
            new KeptConnection { Name = "far", Address = "https://93.184.216.34" },
            // A name stays: whether it is local is asked when it is connected to.
            new KeptConnection { Name = "by name", Address = "http://studio.local:1234" },
            new KeptConnection { Name = Connections.StartedName, Address = "http://127.0.0.1:1", Started = true },
            new KeptConnection { Name = "second started", Started = true },
        ]);

        Assert.Equal(["good", "by name", Connections.StartedName], sound.Select(connection => connection.Name));
        Assert.Equal(string.Empty, sound[2].Address);
    }

    [Fact]
    public void The_settings_file_holds_no_plain_text_of_a_system_prompt_and_reads_it_back()
    {
        var path = Path.Combine(_temp.Path, "axChatLocal.json");
        var settings = ChatSettings.Load(path, out _);
        Assert.True(settings.Change(path, changed => ((ChatSettings)changed).Connections =
            [new KeptConnection { Name = "Work", Dialect = "llama.cpp server", Address = "http://127.0.0.1:9931", SystemPrompt = "Answer as the lighthouse keeper would." }]));

        var text = File.ReadAllText(path);
        Assert.DoesNotContain("lighthouse", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"systemPrompt\"", text, StringComparison.OrdinalIgnoreCase);

        var back = ChatSettings.Load(path, out _);
        Assert.Equal("Answer as the lighthouse keeper would.", Assert.Single(back.Connections).SystemPrompt);
    }

    [Fact]
    public void The_settings_keep_the_connections_and_the_server_and_never_a_key()
    {
        var path = Path.Combine(_temp.Path, "axChatLocal.json");
        var settings = new ChatSettings();
        Assert.True(settings.Change(path, changed =>
        {
            var chat = (ChatSettings)changed;
            (chat.ServerProgram, chat.ModelsFolder, chat.ChatModel) = (@"C:\llama\llama-server.exe", @"C:\models", "qwen");
            chat.LastConnection = Connections.Keep(chat.Connections, "llama.cpp server", "https://127.0.0.1:9931", "qwen", started: false);
        }));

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
        var path = Path.Combine(_temp.Path, "axChatLocal.json");
        File.WriteAllText(path, "{\"lastConnection\": \"gone\", \"modelsMax\": 99}");

        var loaded = ChatSettings.Load(path, out _);

        Assert.Equal(string.Empty, loaded.LastConnection);
        Assert.Equal(16, loaded.ModelsMax);
    }

    [Fact]
    public void A_models_max_of_0_which_the_router_reads_as_no_limit_is_1()
    {
        var path = Path.Combine(_temp.Path, "axChatLocal.json");
        File.WriteAllText(path, "{\"modelsMax\": 0}");

        Assert.Equal(1, ChatSettings.Load(path, out _).ModelsMax);
    }
}
