using AxChatLocal.Core;
using AxKit.Core;
using AxKit.TestShared;

namespace AxChatLocal.Tests;

/// <summary>
/// The saved connections (<see cref="Connections"/>, <see cref="ConnectionKinds"/>, SPEC.md CH-2.1, CH-2.4,
/// CH-2.5, CH-1.3), and the settings that hold them: the table of kinds, a new connection's defaults, a connection saved
/// under its title and changed, restored, its model kept, removed, made sound from a file, never a key; the system
/// prompt encrypted in the settings file.
/// </summary>
[Trait("Holds", "user-data")]
[Trait("Holds", "user-privacy")]
public sealed class ConnectionsTests : IDisposable
{
    private readonly TempFolder _temp = new("axChatLocal");

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void The_kinds_are_llama_cpp_started_by_axChatLocal_then_a_running_server()
    {
        Assert.Equal(["llama.cpp on this computer, started by axChatLocal", "A server that is already running"], ConnectionKinds.All.Select(kind => kind.Row));
        Assert.Same(ConnectionKinds.LlamaCpp, ConnectionKinds.Of(new KeptConnection { Started = true }));
        Assert.Same(ConnectionKinds.Running, ConnectionKinds.Of(new KeptConnection()));
    }

    [Fact]
    public void A_new_connection_has_its_kinds_defaults_under_a_free_title()
    {
        var kept = new List<KeptConnection> { new() { Name = "llama.cpp on this computer", Started = true } };

        var llama = Connections.Blank(kept, ConnectionKinds.LlamaCpp);
        var running = Connections.Blank(kept, ConnectionKinds.Running);

        Assert.Equal(("llama.cpp on this computer 2", true, string.Empty, string.Empty), (llama.Name, llama.Started, llama.Address, llama.ServerProgram));
        Assert.Equal(("A running server", false, "llama.cpp server", "http://127.0.0.1:9931"), (running.Name, running.Started, running.Dialect, running.Address));
        Assert.Equal("You are a helpful assistant. Answer in plain text, briefly and exactly.", Connections.DefaultSystemPrompt);
        Assert.Equal((Connections.DefaultSystemPrompt, Connections.DefaultSystemPrompt), (llama.SystemPrompt, running.SystemPrompt));
        Assert.Single(kept);
    }

    [Fact]
    public void The_new_pages_system_prompt_is_only_a_first_value_and_a_saved_connection_keeps_what_was_saved()
    {
        // Emptied on the page and saved: the connection has none, and nothing puts the sentence back.
        var kept = new List<KeptConnection> { new() { Name = "Old", Address = "https://127.0.0.1:1" } };
        var values = Connections.Blank(kept, ConnectionKinds.Running);
        values.SystemPrompt = string.Empty;
        Assert.Null(Connections.Save(kept, values));
        var path = Path.Combine(_temp.Path, "axChatLocal.json");
        Assert.True(ChatSettings.Load(path, out _).Change(path, changed => ((ChatSettings)changed).Connections = kept));
        var back = ChatSettings.Load(path, out _).Connections;

        Assert.Equal((string.Empty, string.Empty), (back[0].SystemPrompt, back[1].SystemPrompt));
        // The Change page and Fill from a saved connection show what is kept.
        Assert.Equal(string.Empty, Connections.Restored(back, "A running server", ConnectionKinds.Running).SystemPrompt);
        Assert.Equal(string.Empty, Connections.FilledFrom(back[0], "New").SystemPrompt);
    }

    [Fact]
    public void A_new_connection_is_saved_under_its_title_with_its_page_values()
    {
        var kept = new List<KeptConnection>();
        var values = Connections.Blank(kept, ConnectionKinds.LlamaCpp);
        values.Name = " Home model ";
        values.ServerProgram = @"C:\llama\llama-server.exe";
        values.ModelsFolder = @"C:\models";
        values.SystemPrompt = "Answer briefly.";

        Assert.Null(Connections.Save(kept, values));

        var saved = Assert.Single(kept);
        Assert.Equal(("Home model", true, @"C:\llama\llama-server.exe", @"C:\models", "Answer briefly."), (saved.Name, saved.Started, saved.ServerProgram, saved.ModelsFolder, saved.SystemPrompt));
        Assert.NotSame(values, saved);
    }

    [Fact]
    public void A_connection_of_a_title_saved_already_is_replaced_in_its_place()
    {
        var kept = new List<KeptConnection>
        {
            new() { Name = "Work", Dialect = "llama.cpp server", Address = "http://127.0.0.1:9931", Model = "qwen" },
            new() { Name = "Other", Address = "https://127.0.0.1:2" },
        };
        var values = Connections.Blank(kept, ConnectionKinds.Running);
        values.Name = " work ";
        values.Address = "https://studio.local:1234";
        values.ServerProgram = @"C:\llama\llama-server.exe";

        Assert.Null(Connections.Save(kept, values));

        Assert.Equal(2, kept.Count);
        Assert.Equal(("work", "https://studio.local:1234", string.Empty, string.Empty), (kept[0].Name, kept[0].Address, kept[0].ServerProgram, kept[0].Model));
        Assert.Equal("Other", kept[1].Name);
    }

    [Fact]
    public void A_saved_connections_page_saved_keeps_its_title_and_model()
    {
        var kept = new List<KeptConnection> { new() { Name = "Work", Dialect = "llama.cpp server", Address = "http://127.0.0.1:9931", Model = "qwen" } };
        var values = Connections.Restored(kept, "Work", ConnectionKinds.Running);
        values.Address = "https://studio.local:1234";
        values.SystemPrompt = "Be short.";

        Assert.Null(Connections.Save(kept, values));

        var saved = Assert.Single(kept);
        Assert.Equal(("Work", "https://studio.local:1234", "qwen", "Be short."), (saved.Name, saved.Address, saved.Model, saved.SystemPrompt));
    }

    [Fact]
    public void Fill_takes_every_value_of_a_saved_connection_but_the_title()
    {
        var saved = new KeptConnection { Name = "Home", Started = true, ServerProgram = @"C:\llama\llama-server.exe", ModelsFolder = @"C:\models", Model = "qwen", SystemPrompt = "Be short." };

        var filled = Connections.FilledFrom(saved, "Home with tweaks");

        Assert.Equal(("Home with tweaks", true, @"C:\llama\llama-server.exe", @"C:\models", "qwen", "Be short."), (filled.Name, filled.Started, filled.ServerProgram, filled.ModelsFolder, filled.Model, filled.SystemPrompt));
        Assert.Equal("Home", saved.Name);
    }

    [Theory]
    [InlineData("", "Type a title for this connection")]
    [InlineData("  ", "Type a title for this connection")]
    [InlineData("a\tb", "The title is too long or holds a character a title cannot have")]
    public void A_title_that_cannot_be_taken_is_refused_and_nothing_changes(string title, string words)
    {
        var kept = new List<KeptConnection> { new() { Name = "one", Address = "https://127.0.0.1:1" } };
        var values = kept[0].Duplicate();
        values.Name = title;

        Assert.Equal(words, Connections.TitleProblem(title));
        Assert.Equal(words, Connections.Save(kept, values));
        Assert.Equal("one", Assert.Single(kept).Name);
    }

    [Fact]
    public void Restore_gives_the_saved_values_or_the_kinds_defaults()
    {
        var kept = new List<KeptConnection> { new() { Name = "Work", Address = "https://127.0.0.1:1", SystemPrompt = "Be short." } };

        var saved = Connections.Restored(kept, "Work", ConnectionKinds.Running);
        var gone = Connections.Restored(kept, "Gone", ConnectionKinds.LlamaCpp);

        Assert.Equal(("Work", "https://127.0.0.1:1", "Be short."), (saved.Name, saved.Address, saved.SystemPrompt));
        Assert.NotSame(kept[0], saved);
        Assert.True(gone.Started);
    }

    [Fact]
    public void A_change_of_the_server_or_its_address_is_told_apart_from_one_of_the_system_prompt()
    {
        var before = new KeptConnection { Name = "Work", Address = "https://127.0.0.1:1", SystemPrompt = "Be short." };
        var prompt = before.Duplicate();
        prompt.SystemPrompt = "Be long.";
        var address = before.Duplicate();
        address.Address = "https://127.0.0.1:2";

        Assert.False(Connections.ReachesDifferently(before, prompt));
        Assert.True(Connections.ReachesDifferently(before, address));
    }

    [Fact]
    public void The_model_last_used_is_kept_with_its_connection()
    {
        var kept = new List<KeptConnection> { new() { Name = "Work", Address = "https://127.0.0.1:1" } };

        Assert.True(Connections.Used(kept, "work", "qwen"));
        Assert.False(Connections.Used(kept, "gone", "qwen"));
        Assert.Equal("qwen", kept[0].Model);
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
            new KeptConnection { Name = "started", Address = "http://127.0.0.1:1", Started = true, ServerProgram = @"C:\llama\llama-server.exe" },
            new KeptConnection { Name = "second started", Started = true },
            new KeptConnection { Name = "running with a program", Address = "https://127.0.0.1:3", ServerProgram = @"C:\llama\llama-server.exe" },
        ]);

        Assert.Equal(["good", "by name", "started", "second started", "running with a program"], sound.Select(connection => connection.Name));
        Assert.Equal((string.Empty, @"C:\llama\llama-server.exe"), (sound[2].Address, sound[2].ServerProgram));
        Assert.Equal(string.Empty, sound[4].ServerProgram);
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
    public void The_settings_keep_the_saved_connections_with_the_server_and_never_a_key()
    {
        var path = Path.Combine(_temp.Path, "axChatLocal.json");
        var settings = new ChatSettings();
        Assert.True(settings.Change(path, changed =>
        {
            var chat = (ChatSettings)changed;
            chat.Connections =
            [
                new KeptConnection { Name = "Home", Dialect = "llama.cpp server", Started = true, ServerProgram = @"C:\llama\llama-server.exe", ModelsFolder = @"C:\models", Model = "qwen" },
                new KeptConnection { Name = "Studio", Dialect = "llama.cpp server", Address = "https://127.0.0.1:9931", Model = "llama" },
            ];
            chat.LastConnection = "Home";
        }));

        var loaded = ChatSettings.Load(path, out var error);
        var text = File.ReadAllText(path);

        Assert.Null(error);
        Assert.Equal("Home", loaded.LastConnection);
        var home = loaded.Connections[0];
        Assert.Equal((@"C:\llama\llama-server.exe", @"C:\models", "qwen", true), (home.ServerProgram, home.ModelsFolder, home.Model, home.Started));
        Assert.Equal(("https://127.0.0.1:9931", "llama"), (loaded.Connections[1].Address, loaded.Connections[1].Model));
        Assert.Equal(1, loaded.ModelsMax);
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

    [Theory]
    [InlineData("", "Type the path of llama-server.exe, or press Choose the server program")]
    [InlineData("llama-server.exe", "Type the whole path of llama-server.exe, with its drive, such as C:\\llama\\llama-server.exe")]
    [InlineData(@"C:\llama\run.cmd", LlamaServer.NotAProgram)]
    [InlineData(@" ""C:\llama\llama-server.exe"" ", null)]
    [InlineData(@"\\host\share\llama-server.exe", LlamaServer.NotOnADrive)]
    [InlineData(@"\\?\UNC\host\share\llama-server.exe", LlamaServer.NotOnADrive)]
    [InlineData(@"\\.\C:\llama\llama-server.exe", LlamaServer.NotOnADrive)]
    public void The_program_typed_on_the_page_is_judged_without_the_disk(string typed, string? words) =>
        Assert.Equal(words, LlamaServer.ProgramTypedProblem(typed));

    [Theory]
    [InlineData(" ", "Type the path of your model folder, or press Choose the model folder")]
    [InlineData("models", "Type the whole path of your model folder, with its drive, such as C:\\models")]
    [InlineData(@"""D:\models""", null)]
    [InlineData(@"\\host\share\models", LlamaServer.NotOnADrive)]
    public void The_folder_typed_on_the_page_is_judged_without_the_disk(string typed, string? words) =>
        Assert.Equal(words, LlamaServer.FolderTypedProblem(typed));

    [Fact]
    public void A_path_typed_loses_its_spaces_and_the_quotes_of_copy_as_path() =>
        Assert.Equal(@"C:\llama\llama-server.exe", LlamaServer.TypedPath(@"  ""C:\llama\llama-server.exe""  "));

    [Theory]
    [InlineData(@"C:/llama/bin/../llama-server.exe", @"C:\llama\llama-server.exe")]
    [InlineData(@" ""D:\models\.\small"" ", @"D:\models\small")]
    [InlineData("models", "models")]
    [InlineData("", "")]
    public void A_path_is_saved_whole_in_one_spelling_without_the_disk(string typed, string saved) =>
        Assert.Equal(saved, LlamaServer.SavedPath(typed));

    [Fact]
    public void A_program_or_folder_off_a_drive_is_refused_at_the_start_before_the_disk_is_asked()
    {
        // A settings file written by hand: the start's own check refuses a share before File.Exists would reach its host.
        Assert.Equal(LlamaServer.NotOnADrive, LlamaServer.ProgramProblem(@"\\host\share\llama-server.exe"));
        Assert.Equal(LlamaServer.NotOnADrive, LlamaServer.FolderProblem(@"\\host\share\models"));
    }

    [Fact]
    public void A_connection_saved_in_one_window_survives_another_windows_write()
    {
        // Each window applies its change by title to the file's own list, never sets the list whole from its copies.
        var path = Path.Combine(_temp.Path, "axChatLocal.json");
        var first = ChatSettings.Load(path, out _);
        var second = ChatSettings.Load(path, out _);
        var work = new KeptConnection { Name = "Work", Dialect = "llama.cpp server", Address = "http://127.0.0.1:9931" };
        var lab = new KeptConnection { Name = "Lab", Dialect = "llama.cpp server", Address = "http://127.0.0.1:9932" };

        Assert.True(first.Change(path, settings => Connections.SaveTo((ChatSettings)settings, work)));
        Assert.True(second.Change(path, settings => Connections.SaveTo((ChatSettings)settings, lab)));
        Assert.True(second.Change(path, settings => Connections.UsedIn((ChatSettings)settings, "work", "qwen")));

        var loaded = ChatSettings.Load(path, out _);
        Assert.Equal(["Work", "Lab"], loaded.Connections.Select(connection => connection.Name));
        Assert.Equal(("qwen", "Work"), (loaded.Connections[0].Model, loaded.LastConnection));

        Assert.True(first.Change(path, settings => Connections.RemoveFrom((ChatSettings)settings, "Work")));
        loaded = ChatSettings.Load(path, out _);
        Assert.Equal(("Lab", string.Empty), (Assert.Single(loaded.Connections).Name, loaded.LastConnection));
    }

    [Fact]
    public void A_settings_file_with_the_removed_members_and_a_started_connection_without_a_program_loads_without_an_error()
    {
        var path = Path.Combine(_temp.Path, "axChatLocal.json");
        File.WriteAllText(path, "{\"dialect\": \"llama.cpp server\", \"address\": \"http://127.0.0.1:9931\", \"model\": \"qwen\", \"serverProgram\": \"C:\\\\llama\\\\llama-server.exe\", \"modelsFolder\": \"C:\\\\models\", \"chatModel\": \"qwen\", "
            + "\"connections\": [{\"name\": \"Home\", \"started\": true}], \"lastConnection\": \"Home\"}");

        var loaded = ChatSettings.Load(path, out var error);

        Assert.Null(error);
        var home = Assert.Single(loaded.Connections);
        Assert.Equal(("Home", true, string.Empty, string.Empty), (home.Name, home.Started, home.ServerProgram, home.ModelsFolder));
        Assert.Equal("Home", loaded.LastConnection);
    }

    [Fact]
    public void The_key_of_an_address_no_connection_reaches_any_more_is_named_to_be_forgotten()
    {
        var work = new KeptConnection { Name = "Work", Address = "http://127.0.0.1:9931" };
        var same = new KeptConnection { Name = "Also work", Address = "http://127.0.0.1:9931" };
        var other = new KeptConnection { Name = "Lab", Address = "http://127.0.0.1:9932" };
        var llama = new KeptConnection { Name = "Home", Started = true };

        // Deleted or replaced at another address, with no other connection at its address: its key goes.
        Assert.Equal(new Uri("http://127.0.0.1:9931"), Connections.KeyLeftBehind(work, [other]));
        // Another connection still reaches the address: the key stays.
        Assert.Null(Connections.KeyLeftBehind(work, [same, other]));
        // Replaced at the same address: the key stays.
        Assert.Null(Connections.KeyLeftBehind(work, [new KeptConnection { Name = "Work", Address = "http://127.0.0.1:9931" }]));
        // A new connection, or the server axChatLocal starts, whose key is new at every start: nothing.
        Assert.Null(Connections.KeyLeftBehind(null, [other]));
        Assert.Null(Connections.KeyLeftBehind(llama, []));
    }

    [Fact]
    public void Safety_names_the_program_the_running_server_was_started_with_whatever_became_of_its_connection()
    {
        var home = new KeptConnection { Name = "Home", Started = true, ServerProgram = @"C:\new\llama-server.exe" };
        var lab = new KeptConnection { Name = "Lab", Started = true, ServerProgram = @"C:\lab\llama-server.exe" };
        var running = new KeptConnection { Name = "Home", Address = "http://127.0.0.1:9931" };

        // Its program changed, its connection deleted, or replaced by a running server's: the running program.
        Assert.Equal(@"C:\old\llama-server.exe", Connections.ProgramNamed(@"C:\old\llama-server.exe", [home, lab], "Home"));
        Assert.Equal(@"C:\old\llama-server.exe", Connections.ProgramNamed(@"C:\old\llama-server.exe", [lab], "Lab"));
        Assert.Equal(@"C:\old\llama-server.exe", Connections.ProgramNamed(@"C:\old\llama-server.exe", [running], "Home"));
        // None running: the one used last when it is llama.cpp's, else the first llama.cpp one, else none.
        Assert.Equal(@"C:\lab\llama-server.exe", Connections.ProgramNamed(null, [home, lab], "Lab"));
        Assert.Equal(@"C:\new\llama-server.exe", Connections.ProgramNamed(null, [running, home, lab], "Home 2"));
        Assert.Equal(string.Empty, Connections.ProgramNamed(null, [running], "Home"));
    }

    [Fact]
    public void A_page_that_saved_another_program_or_folder_than_the_running_server_has_is_told_so()
    {
        var home = new KeptConnection { Name = "Home", Started = true, ServerProgram = @"C:\llama\llama-server.exe", ModelsFolder = @"C:\models" };

        Assert.False(Connections.StartedDifferently(home, @"c:\llama\LLAMA-SERVER.exe", @"C:\models", 8192));
        Assert.True(Connections.StartedDifferently(home, @"C:\old\llama-server.exe", @"C:\models", 8192));
        Assert.True(Connections.StartedDifferently(home, @"C:\llama\llama-server.exe", @"C:\other", 8192));
        Assert.True(Connections.StartedDifferently(home, @"C:\llama\llama-server.exe", @"C:\models", 4096));
    }

    [Fact]
    public void A_connection_saved_before_the_context_size_was_kept_reads_as_8192()
    {
        var path = Path.Combine(_temp.Path, "axChatLocal.json");
        File.WriteAllText(path, "{\"connections\": [{\"name\": \"Home\", \"started\": true, \"serverProgram\": \"C:\\\\llama\\\\llama-server.exe\", \"modelsFolder\": \"C:\\\\models\"}], \"lastConnection\": \"Home\"}");

        var loaded = ChatSettings.Load(path, out var error);

        Assert.Null(error);
        Assert.Equal(8192, Assert.Single(loaded.Connections).ContextSize);
    }

    [Fact]
    public void The_context_size_is_kept_with_its_llama_connection_and_carried_by_fill_and_restore()
    {
        var path = Path.Combine(_temp.Path, "axChatLocal.json");
        var settings = ChatSettings.Load(path, out _);
        var home = new KeptConnection { Name = "Home", Dialect = "llama.cpp server", Started = true, ServerProgram = @"C:\llama\llama-server.exe", ModelsFolder = @"C:\models", ContextSize = 16384 };
        Assert.True(settings.Change(path, changed => Connections.SaveTo((ChatSettings)changed, home)));

        var loaded = ChatSettings.Load(path, out _);
        var kept = Assert.Single(loaded.Connections);

        Assert.Equal(16384, kept.ContextSize);
        Assert.Equal(16384, Connections.FilledFrom(kept, "Home 2").ContextSize);
        Assert.Equal(16384, Connections.Restored(loaded.Connections, "Home", ConnectionKinds.LlamaCpp).ContextSize);
        Assert.Equal(8192, Connections.Blank(loaded.Connections, ConnectionKinds.LlamaCpp).ContextSize);
    }

    [Fact]
    public void A_context_size_the_page_would_refuse_or_one_of_a_running_server_is_8192()
    {
        var sound = Connections.Sound(
        [
            new KeptConnection { Name = "small", Started = true, ContextSize = 512 },
            new KeptConnection { Name = "large", Started = true, ContextSize = 1_000_000 },
            new KeptConnection { Name = "fine", Started = true, ContextSize = 32768 },
            new KeptConnection { Name = "running", Address = "http://127.0.0.1:9931", ContextSize = 32768 },
        ]);

        Assert.Equal([8192, 8192, 32768, 8192], sound.Select(connection => connection.ContextSize));
    }

    [Fact]
    public void A_changed_context_size_counts_from_the_next_start()
    {
        var before = new KeptConnection { Name = "Home", Started = true, ContextSize = 8192 };
        var after = before.Duplicate();
        after.ContextSize = 4096;

        Assert.True(Connections.ReachesDifferently(before, after));
        Assert.False(Connections.ReachesDifferently(before, before.Duplicate()));
    }

    [Fact]
    public void No_notice_title_or_form_of_the_window_is_recorded_with_a_connections_title()
    {
        // The window's recent actions, which a report's fuller form carries, keep a notice by its title: every form of
        // axChatLocal names what is recorded in fixed words, and every title made with a value says what to record
        // instead, but the offer to shorten, whose value is a count of exchanges.
        var root = SourceTexts.RepositoryRoot();
        var found = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src", "AxChatLocal"), "*.cs"))
        {
            var text = File.ReadAllText(file).ReplaceLineEndings("\n");
            // A call is read to the next empty line, which no call of the window holds inside it.
            string CallAt(int at) => text[at..(text.IndexOf("\n\n", at, StringComparison.Ordinal) is var end and >= 0 ? end : text.Length)];
            foreach (System.Text.RegularExpressions.Match form in System.Text.RegularExpressions.Regex.Matches(text, @"\bShowForm\("))
            {
                if (!CallAt(form.Index).Contains("recorded:", StringComparison.Ordinal))
                {
                    found.Add($"{Path.GetFileName(file)}: a form without recorded: at {form.Index}");
                }
            }

            foreach (System.Text.RegularExpressions.Match title in System.Text.RegularExpressions.Regex.Matches(text, @"(Notice\.(Ask|Plain)|new Notice)\(\$"""))
            {
                var call = CallAt(title.Index);
                if (!call.Contains("Recorded =", StringComparison.Ordinal) && !call.Contains("send it without {left}?", StringComparison.Ordinal))
                {
                    found.Add($"{Path.GetFileName(file)}: a title made with a value and no Recorded: {call[..Math.Min(60, call.Length)]}");
                }
            }
        }

        Assert.Empty(found);
    }

    [Fact]
    public void A_title_no_connection_has_is_said_with_the_title()
    {
        Assert.EndsWith(" Lab at home", Connections.NoneTitled("Lab at home"), StringComparison.Ordinal);
        Assert.NotEqual(Connections.NoneTitled("A"), Connections.NoneTitled("B"));
    }

    [Fact]
    public void The_window_types_none_of_the_sentences_that_stand_beside_their_Core_class()
    {
        // Each stands once, in Connections or ModelChoice, and the window calls it: typed again in the window, two
        // copies could part. The caution's rule is ModelChoice.CautionWho's alone.
        string[] typedAgain = ["\"No connection is titled", "\"Asking the server for its models\"", "\"Choose the model\"", "\"the server's model\"", "== \"none\""];
        var root = SourceTexts.RepositoryRoot();
        var found = Directory.GetFiles(Path.Combine(root, "src", "AxChatLocal"), "*.cs")
            .SelectMany(file => typedAgain.Where(words => File.ReadAllText(file).Contains(words, StringComparison.Ordinal)).Select(words => $"{Path.GetFileName(file)}: {words}"))
            .ToList();

        Assert.Empty(found);
    }

    [Fact]
    public void A_models_max_of_0_which_the_router_reads_as_no_limit_is_1()
    {
        var path = Path.Combine(_temp.Path, "axChatLocal.json");
        File.WriteAllText(path, "{\"modelsMax\": 0}");

        Assert.Equal(1, ChatSettings.Load(path, out _).ModelsMax);
    }
}
