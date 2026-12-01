using AxChat.Core;
using AxKit.Core;

namespace AxChat.Tests;

/// <summary>
/// What the second look at the kept conversations found (batch C4, commit 36991f83; batch C4b): the server a
/// conversation was held with kept as a keyed mark (H1), the system prompt encrypted (H2), one window per kept file and
/// no name taken twice (M1), no host in a kept file (M2), a shortening offered only when it can fit (M3), and the Lows:
/// a write that fails answers with words (L4), the retention's leftover temporary files (L2), a purpose for axChat's
/// blobs (L5), ASCII digits alone in a kept name (L6), the too-long forms read only as the servers write them (L7).
/// </summary>
public sealed class KeptSecondLookTests : IDisposable
{
    private readonly TempFolder _temp = new("axChat");

    public void Dispose() => _temp.Dispose();

    // ---- H2: the system prompt is encrypted ----

    [Fact]
    public void The_settings_file_holds_no_plain_text_of_a_system_prompt_and_reads_it_back()
    {
        var path = Path.Combine(_temp.Path, "axChat.json");
        var settings = ChatSettings.Load(path, out _);
        settings.Connections.Add(new KeptConnection { Name = "Work", Dialect = "llama.cpp server", Address = "http://127.0.0.1:9931", SystemPrompt = "Answer as the lighthouse keeper would." });
        settings.Save(path);

        var text = File.ReadAllText(path);
        Assert.DoesNotContain("lighthouse", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"systemPrompt\"", text, StringComparison.OrdinalIgnoreCase);

        var back = ChatSettings.Load(path, out _);
        Assert.Equal("Answer as the lighthouse keeper would.", Assert.Single(back.Connections).SystemPrompt);
    }

    // ---- M2: what a kept file holds ----

    [Fact]
    public void A_kept_conversations_json_holds_no_host_and_no_connections_name()
    {
        var key = new byte[32];
        var mark = HeldServer.Mark(key, HeldServer.Canonical(new Uri("http://127.0.0.1:9931")));
        var json = KeptConversations.ToJson(new KeptConversation(new DateTime(2026, 11, 30, 16, 12, 0), mark, "llama.cpp server", "qwen.gguf", [new Turn(Role.User, "hello"), new Turn(Role.Assistant, "hi")]));

        Assert.DoesNotContain("127.0.0.1", json);
        Assert.DoesNotContain("9931", json);
        Assert.DoesNotContain("\"connection\"", json);
        Assert.Equal(mark, KeptConversations.FromJson(json)!.Server);
        // A file of batch C4 named its connection: the name is not read, and its server is none.
        Assert.Equal(string.Empty, KeptConversations.FromJson("""{"version":1,"connection":"llama.cpp server, 127.0.0.1","turns":[]}""")!.Server);
    }

    // ---- H1: an opened conversation never reaches another server silently ----

    [Fact]
    public void A_server_mark_is_the_same_for_the_same_server_and_none_for_another()
    {
        var key = new byte[32];
        key[0] = 7;
        var held = HeldServer.Mark(key, HeldServer.Canonical(new Uri("http://127.0.0.1:9931/")));

        Assert.True(HeldServer.IsMarkOf(held, key, HeldServer.Canonical(new Uri("http://127.0.0.1:9931"))));
        Assert.False(HeldServer.IsMarkOf(held, key, HeldServer.Canonical(new Uri("http://127.0.0.1:9932"))));
        Assert.False(HeldServer.IsMarkOf(held, key, HeldServer.Canonical(new Uri("https://api.example.com"))));
        Assert.False(HeldServer.IsMarkOf(held, new byte[32], HeldServer.Canonical(new Uri("http://127.0.0.1:9931"))));
        Assert.False(HeldServer.IsMarkOf(string.Empty, key, HeldServer.Canonical(new Uri("http://127.0.0.1:9931"))));
        // The server axChat starts is one server whatever its port.
        Assert.True(HeldServer.IsMarkOf(HeldServer.Mark(key, HeldServer.StartedServer), key, HeldServer.StartedServer));
        Assert.DoesNotContain("127.0.0.1", held);
    }

    [Fact]
    public void The_marks_key_is_kept_once_for_this_account_and_read_back()
    {
        var file = Path.Combine(_temp.Path, "keys", "axChat-server-mark.key");

        var made = HeldServer.Key(file);
        var again = HeldServer.Key(file);

        Assert.NotNull(made);
        Assert.Equal(made, again);
        var text = File.ReadAllText(file);
        Assert.Null(UserSecret.Unprotect(text));
        Assert.NotNull(UserSecret.Unprotect(text, HeldServer.Purpose));
        // One this account cannot read is replaced: the marks made with it then match no server.
        File.WriteAllText(file, "bm90IGEga2V5");
        var replaced = HeldServer.Key(file);
        Assert.NotNull(replaced);
        Assert.NotEqual(made, replaced);
    }

    [Fact]
    public void A_kept_file_holds_the_mark_of_its_server_and_reads_it_back()
    {
        var key = HeldServer.Key(Path.Combine(_temp.Path, "mark.key"))!;
        var mark = HeldServer.Mark(key, HeldServer.Canonical(new Uri("http://127.0.0.1:9931")));
        var (name, hold, problem) = KeptConversations.WriteNew(_temp.Path, new DateTime(2026, 11, 30, 16, 12, 0), Conversation(mark));
        using (hold)
        {
            Assert.Null(problem);
            var back = KeptConversations.Read(_temp.Path, name!)!;
            Assert.True(HeldServer.IsMarkOf(back.Server, key, HeldServer.Canonical(new Uri("http://127.0.0.1:9931/"))));
            Assert.False(HeldServer.IsMarkOf(back.Server, key, HeldServer.Canonical(new Uri("http://192.168.1.20:9931"))));
        }
    }

    // ---- M1: one window per kept file, and no name taken twice ----

    private static KeptConversation Conversation(string mark = "") =>
        new(new DateTime(2026, 11, 30, 16, 12, 0), mark, "llama.cpp server", "qwen.gguf", [new Turn(Role.User, "Name three colours."), new Turn(Role.Assistant, "Red, orange and teal.")]);

    [Fact]
    public void Two_windows_that_list_the_same_names_never_take_one_name()
    {
        // (a) The reviewer's race: both listed the folder before either wrote, and were given one name.
        var started = new DateTime(2026, 11, 30, 17, 0, 0);
        var taken = KeptConversations.NamesIn(_temp.Path);
        Assert.Equal(KeptConversations.NameFor(started, taken), KeptConversations.NameFor(started, taken));

        var first = KeptConversations.WriteNew(_temp.Path, started, Conversation());
        var second = KeptConversations.WriteNew(_temp.Path, started, Conversation());
        using (first.Hold)
        using (second.Hold)
        {
            Assert.Equal("2026-11-30 1700 1.axchat", first.Name);
            Assert.Equal("2026-11-30 1700 2.axchat", second.Name);
        }

        // A name whose file came meanwhile is never written over.
        Assert.Equal(KeptConversations.TakenWords, KeptConversations.Create(_temp.Path, "2026-11-30 1700 1.axchat", Conversation()));
    }

    [Fact]
    public void A_kept_file_is_held_by_one_window_at_a_time()
    {
        // (b) A second window is told it is open elsewhere, and neither its Delete nor the retention removes it.
        var (name, hold, _) = KeptConversations.WriteNew(_temp.Path, new DateTime(2026, 10, 1, 10, 0, 0), Conversation());
        Assert.NotNull(hold);
        Assert.Null(KeptHold.Take(_temp.Path, name!));
        Assert.Equal(KeptConversations.HeldElsewhereWords, KeptConversations.Remove(_temp.Path, name!));

        // (d) The retention passes over a file another window holds.
        File.SetLastWriteTimeUtc(Path.Combine(_temp.Path, name!), DateTime.UtcNow.AddDays(-90));
        Assert.Equal(0, KeptConversations.RemoveExpired(_temp.Path, KeepFor.Month, DateTime.UtcNow));
        Assert.True(File.Exists(Path.Combine(_temp.Path, name!)));

        // The window's own hold removes it (Delete of the conversation shown).
        Assert.Null(KeptConversations.Remove(_temp.Path, name!, hold));
        hold!.Dispose();
        using var after = KeptHold.Take(_temp.Path, name!);
        Assert.NotNull(after);
    }

    [Fact]
    public void A_rewrite_never_makes_a_file_that_is_gone_again()
    {
        // (c) Removed outside the window, or for its age: the next write says so and makes nothing.
        var (name, hold, _) = KeptConversations.WriteNew(_temp.Path, new DateTime(2026, 11, 30, 16, 12, 0), Conversation());
        using (hold)
        {
            Assert.Null(KeptConversations.Rewrite(_temp.Path, name!, Conversation()));
            File.Delete(Path.Combine(_temp.Path, name!));

            Assert.Equal(KeptConversations.GoneWords, KeptConversations.Rewrite(_temp.Path, name!, Conversation()));
            Assert.Empty(Directory.GetFiles(_temp.Path));
        }
    }

    [Fact]
    public void A_write_that_fails_answers_with_words_and_never_throws()
    {
        // L4: a conversation that cannot be encoded (a lone surrogate) or a folder that cannot be made gives words.
        var broken = Conversation() with { Turns = [new Turn(Role.User, "a" + (char)0xD83D)] };
        var file = _temp.File("not a folder", "x");

        Assert.NotNull(KeptConversations.WriteNew(file, new DateTime(2026, 11, 30, 16, 12, 0), Conversation()).Problem);
        var written = KeptConversations.WriteNew(_temp.Path, new DateTime(2026, 11, 30, 16, 12, 0), broken);
        written.Hold?.Dispose();
        Assert.True(written.Problem is not null || KeptConversations.Read(_temp.Path, written.Name!) is not null);
    }

    [Fact]
    public void Nothing_of_the_window_logs_a_path_or_a_systems_words()
    {
        // L4 and CH-7.4, the class: the window base's Fail logs its message whole, so the window never calls it, and no
        // log line of axChat's carries an exception's words, a write's reason or a path.
        var root = AxKit.TestShared.SourceTexts.RepositoryRoot();
        var found = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src", "AxChat"), "*.cs"))
        {
            foreach (var (line, number) in File.ReadAllLines(file).Select((line, index) => (line, index + 1)))
            {
                var code = line.Trim();
                if (code.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                if (System.Text.RegularExpressions.Regex.IsMatch(code, @"(^|[^\w.])Fail\(")
                    || (code.Contains("Log.", StringComparison.Ordinal) && System.Text.RegularExpressions.Regex.IsMatch(code, @"\b(ex|problem|path|words|failure)\b")))
                {
                    found.Add($"{Path.GetFileName(file)}:{number}");
                }
            }
        }

        Assert.Empty(found);
    }

    [Fact]
    public void A_file_kept_before_the_purpose_is_read_as_before()
    {
        // L5: a file of batch C4 was protected without a purpose; it is read, and written with one at its next write.
        var name = "2026-11-30 1612 1.axchat";
        _temp.File(name, UserSecret.Protect(KeptConversations.ToJson(Conversation())));

        Assert.NotNull(KeptConversations.Read(_temp.Path, name));
        Assert.Null(KeptConversations.Rewrite(_temp.Path, name, Conversation()));
        Assert.Null(UserSecret.Unprotect(File.ReadAllText(Path.Combine(_temp.Path, name))));
        Assert.NotNull(KeptConversations.Read(_temp.Path, name));
    }

    [Fact]
    public void A_key_kept_before_the_purpose_is_read_as_before_and_a_new_one_has_it()
    {
        var address = new Uri("http://127.0.0.1:9931");
        File.WriteAllText(ChatKeys.FileFor(_temp.Path, address), UserSecret.Protect("old key"));
        Assert.Equal("old key", ChatKeys.Read(_temp.Path, address));

        Assert.True(ChatKeys.Keep(_temp.Path, address, "new key"));
        Assert.Null(UserSecret.Unprotect(File.ReadAllText(ChatKeys.FileFor(_temp.Path, address))));
        Assert.Equal("new key", ChatKeys.Read(_temp.Path, address));
    }

    [Fact]
    public void The_offer_says_the_system_prompt_is_always_sent_and_the_failure_names_it()
    {
        Assert.Contains("after the connection's system prompt, which is always sent", ContextShortening.Offer(1, 2, new ContextOverflow(3000, 2048), systemPrompt: true));
        Assert.DoesNotContain("system prompt", ContextShortening.Offer(1, 2, new ContextOverflow(3000, 2048), systemPrompt: false));
        Assert.Equal("The system prompt and the message are longer than the model takes: even without every earlier exchange. The system prompt is always sent: Session, Connections changes it", ContextShortening.NothingFits("Answer briefly.", exchangesSent: true));
        Assert.Equal("The message alone is longer than the model takes: nothing earlier is left to leave out", ContextShortening.NothingFits(string.Empty, exchangesSent: false));
    }

    // ---- M3: the shortening offers only what can fit ----

    [Fact]
    public void Nothing_is_offered_when_even_leaving_out_every_exchange_cannot_fit()
    {
        // The reviewer's probe: a system prompt of 10000 characters alone is far over a context of 1000 tokens.
        var turns = new List<Turn>
        {
            new(Role.User, new string('a', 100), 1), new(Role.Assistant, new string('b', 100), 1),
            new(Role.User, new string('c', 100), 2), new(Role.Assistant, new string('d', 100), 2),
            new(Role.User, new string('e', 100), 3),
        };

        Assert.Equal(0, ContextShortening.Count(turns, new string('s', 10000), new ContextOverflow(5000, 1000)));
        // A message far longer than the context, with no system prompt: nothing fits either.
        Assert.Equal(0, ContextShortening.Count(turns, string.Empty, new ContextOverflow(50000, 1000)));
        // Leaving one out is enough: one is offered, as before.
        Assert.Equal(1, ContextShortening.Count(turns, string.Empty, new ContextOverflow(1500, 1500)));
    }

    // ---- L2: the retention's leftover temporary files ----

    [Fact]
    public void The_retention_removes_a_kept_files_leftover_temporary_file_older_than_its_cutoff()
    {
        var now = DateTime.UtcNow;
        var oldTemporary = _temp.File("2026-10-01 1000 1.axchat.0123456789abcdef0123456789abcdef.tmp", "x");
        var freshTemporary = _temp.File("2026-11-29 1000 1.axchat.fedcba9876543210fedcba9876543210.tmp", "x");
        var stranger = _temp.File("notes.0123456789abcdef0123456789abcdef.tmp", "x");
        File.SetLastWriteTimeUtc(oldTemporary, now.AddDays(-40));
        File.SetLastWriteTimeUtc(stranger, now.AddDays(-400));

        KeptConversations.RemoveExpired(_temp.Path, KeepFor.Month, now);

        Assert.False(File.Exists(oldTemporary));
        Assert.True(File.Exists(freshTemporary));
        Assert.True(File.Exists(stranger));
    }

    // ---- L6: ASCII digits alone ----

    [Theory]
    [InlineData("2026-11-30 1612 ١.axchat")]
    [InlineData("٢٠٢٦-11-30 1612 1.axchat")]
    [InlineData("2026-11-30 ١٦١٢ 1.axchat")]
    public void A_name_with_digits_other_than_ascii_is_no_kept_name(string name)
    {
        Assert.False(KeptConversations.IsKeptName(name));
    }

    // ---- L7: the too-long forms the servers write, and no other ----

    [Theory]
    [InlineData("""{"error":{"message":"Rate limit: maximum context length is 99999999999 tokens"}}""")]
    [InlineData("""{"error":{"message":"The limiter says the context size has been exceeded for this hour"}}""")]
    [InlineData("""{"error":{"message":"Your quota: maximum context length is 8192 tokens","type":"rate_limit_error"}}""")]
    public void Words_that_only_look_like_a_too_long_conversation_are_no_overflow(string body)
    {
        Assert.Null(OpenAiChat.Overflow(body));
    }

    [Fact]
    public void A_number_past_an_int_is_no_number()
    {
        Assert.Equal(new ContextOverflow(0, 8192), OpenAiChat.Overflow("""{"error":{"message":"This model's maximum context length is 8192 tokens. However, your messages resulted in 99999999999 tokens.","code":"context_length_exceeded"}}"""));
        Assert.Equal(new ContextOverflow(6029, 0), OpenAiChat.Overflow("""{"error":{"code":400,"message":"the request exceeds the available context size, try increasing it","type":"exceed_context_size_error","n_prompt_tokens":6029,"n_ctx":99999999999}}"""));
    }

    [Fact]
    public void The_streams_error_as_a_plain_string_is_read_only_as_llama_cpp_writes_it()
    {
        Assert.Equal(new ContextOverflow(0, 0), OpenAiChat.Overflow("""{"error":"Context size has been exceeded."}"""));
        Assert.Null(OpenAiChat.Overflow("""{"error":"Context size has been exceeded? No, a rate limit."}"""));
    }
}
