using AxChat.Core;
using AxKit.Core;
using AxKit.TestShared;

namespace AxChat.Tests;

/// <summary>
/// The kept conversations (<see cref="KeptConversations"/>, SPEC.md CH-5.3; local-system.md D1, D4): a kept file
/// encrypted whole for the Windows account, holding no plain text of a turn or of its connection's name, read back
/// equal; its name the date, the time and a number, never a word of the conversation, taken only where no file has
/// it; a rewrite that never makes a removed file again; the list read newest first by its date and first words; the
/// retention's removal by the date a file was last written, which touches nothing but kept files and their leftover
/// temporary files; the settings that turn it on (off at first) and say how long (a month at first).
/// </summary>
public sealed class KeptConversationsTests : IDisposable
{
    private readonly TempFolder _temp = new("axChat");

    public void Dispose() => _temp.Dispose();

    private static KeptConversation Sample(DateTime started) => new(started, "Work model", "llama.cpp server", "qwen2.5-0.5b-instruct-q4_k_m.gguf",
    [
        new Turn(Role.User, "Name three colours of the lighthouse keeper's boat.", LeftOut: true),
        new Turn(Role.Assistant, "Red, orange and teal.", LeftOut: true),
        new Turn(Role.User, "Which of them is warmest?"),
        new Turn(Role.Assistant, "Orange, by a whisker."),
    ]);

    [Fact]
    public void A_kept_file_holds_no_plain_text_of_a_turn_and_reads_back_equal()
    {
        var conversation = Sample(new DateTime(2026, 11, 30, 16, 12, 0));
        var name = KeptConversations.NameOf(conversation.Started, 1);

        Assert.Null(KeptConversations.Create(_temp.Path, name, conversation));

        var raw = File.ReadAllText(Path.Combine(_temp.Path, name));
        foreach (var words in new[] { "lighthouse", "whisker", "Orange", "qwen", "llama.cpp", "Work model", "turns", "assistant" })
        {
            Assert.DoesNotContain(words, raw, StringComparison.OrdinalIgnoreCase);
        }

        // The text is Windows' protection of the JSON, which only this account can undo, and only for its purpose.
        Assert.NotNull(UserSecret.Unprotect(raw, KeptConversations.Purpose));
        Assert.Null(UserSecret.Unprotect(raw));
        var back = KeptConversations.Read(_temp.Path, name);
        Assert.NotNull(back);
        Assert.Equal(conversation.Started, back.Started);
        Assert.Equal((conversation.Connection, conversation.Dialect, conversation.Model), (back.Connection, back.Dialect, back.Model));
        Assert.Equal(conversation.Turns, back.Turns);
    }

    [Fact]
    public void The_json_inside_holds_the_connections_name_and_never_an_address_or_a_key()
    {
        var json = KeptConversations.ToJson(Sample(new DateTime(2026, 11, 30, 16, 12, 0)));

        Assert.Contains("\"connection\":\"Work model\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("127.0.0.1", json, StringComparison.Ordinal);
        Assert.DoesNotContain("key", json, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Work model", KeptConversations.FromJson(json)!.Connection);
        Assert.Equal(string.Empty, KeptConversations.FromJson("""{"version":1,"turns":[]}""")!.Connection);
    }

    [Fact]
    public void A_blob_of_this_account_protected_for_no_purpose_is_no_kept_conversation()
    {
        var name = "2026-11-30 1612 1.axchat";
        _temp.File(name, UserSecret.Protect(KeptConversations.ToJson(Sample(new DateTime(2026, 11, 30, 16, 12, 0)))));

        Assert.Null(KeptConversations.Read(_temp.Path, name));
    }

    [Fact]
    public void Two_windows_never_take_one_name()
    {
        var started = new DateTime(2026, 11, 30, 17, 0, 0);

        var first = KeptConversations.WriteNew(_temp.Path, started, Sample(started));
        var second = KeptConversations.WriteNew(_temp.Path, started, Sample(started));

        Assert.Equal("2026-11-30 1700 1.axchat", first.Name);
        Assert.Equal("2026-11-30 1700 2.axchat", second.Name);
        Assert.Null(first.Problem ?? second.Problem);
        // A name whose file came meanwhile is never written over.
        Assert.Equal(KeptConversations.TakenWords, KeptConversations.Create(_temp.Path, "2026-11-30 1700 1.axchat", Sample(started)));
    }

    [Fact]
    public void A_rewrite_never_makes_a_file_that_is_gone_again()
    {
        // Removed in another window, outside axChat, or for its age: the next write says so and makes nothing.
        var started = new DateTime(2026, 11, 30, 16, 12, 0);
        var (name, _) = KeptConversations.WriteNew(_temp.Path, started, Sample(started));
        Assert.Null(KeptConversations.Rewrite(_temp.Path, name!, Sample(started)));
        File.Delete(Path.Combine(_temp.Path, name!));

        Assert.Equal(KeptConversations.GoneWords, KeptConversations.Rewrite(_temp.Path, name!, Sample(started)));
        Assert.Empty(Directory.GetFiles(_temp.Path));
    }

    [Fact]
    public void A_file_opened_in_two_windows_takes_the_last_save()
    {
        var started = new DateTime(2026, 11, 30, 16, 12, 0);
        var (name, _) = KeptConversations.WriteNew(_temp.Path, started, Sample(started));
        var one = Sample(started) with { Turns = [new Turn(Role.User, "from the first window"), new Turn(Role.Assistant, "a reply")] };
        var other = Sample(started) with { Turns = [new Turn(Role.User, "from the second window"), new Turn(Role.Assistant, "a reply")] };

        Assert.Null(KeptConversations.Rewrite(_temp.Path, name!, one));
        Assert.Null(KeptConversations.Rewrite(_temp.Path, name!, other));

        Assert.Equal("from the second window", KeptConversations.Read(_temp.Path, name!)!.Turns[0].Text);
    }

    [Fact]
    public void A_write_that_fails_answers_with_words_and_never_throws()
    {
        // A conversation that cannot be encoded (a lone surrogate) or a folder that cannot be made gives words.
        var started = new DateTime(2026, 11, 30, 16, 12, 0);
        var broken = Sample(started) with { Turns = [new Turn(Role.User, "a" + (char)0xD83D)] };
        var file = _temp.File("not a folder", "x");

        Assert.NotNull(KeptConversations.WriteNew(file, started, Sample(started)).Problem);
        var written = KeptConversations.WriteNew(_temp.Path, started, broken);
        Assert.True(written.Problem is not null || KeptConversations.Read(_temp.Path, written.Name!) is not null);
    }

    [Fact]
    public void Nothing_of_the_window_logs_a_path_or_a_systems_words()
    {
        // CH-7.4, the class: the window base's Fail logs its message whole, so the window never calls it, and no log
        // line of axChat's carries an exception's words, a write's reason or a path.
        var root = SourceTexts.RepositoryRoot();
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
    public void A_file_of_another_account_or_damaged_is_not_read()
    {
        var name = "2026-11-30 1612 1.axchat";
        _temp.File(name, "bm90IGEga2VwdCBjb252ZXJzYXRpb24=");

        Assert.Null(KeptConversations.Read(_temp.Path, name));
        var entry = Assert.Single(KeptConversations.List(_temp.Path));
        Assert.False(entry.Readable);
        Assert.Equal("30 November 2026, 16:12: cannot be read; it was kept for another Windows account, or is damaged", KeptConversations.Row(entry));
    }

    [Fact]
    public void The_name_is_the_date_the_time_and_a_number_and_holds_no_word_of_the_conversation()
    {
        var started = new DateTime(2026, 11, 30, 16, 12, 45);

        Assert.Equal("2026-11-30 1612 1.axchat", KeptConversations.NameOf(started, 1));
        Assert.Equal("2026-11-30 1612 3.axchat", KeptConversations.NameOf(started, 3));
        Assert.Equal(new DateTime(2026, 11, 30, 16, 12, 0), KeptConversations.StartedOf("2026-11-30 1612 2.axchat"));
    }

    [Theory]
    [InlineData("2026-11-30 1612 ١.axchat")]
    [InlineData("٢٠٢٦-11-30 1612 1.axchat")]
    [InlineData("2026-11-30 ١٦١٢ 1.axchat")]
    public void A_name_with_digits_other_than_ascii_is_no_kept_name(string name)
    {
        Assert.False(KeptConversations.IsKeptName(name));
    }

    [Theory]
    [InlineData("Name three colours.axchat")]
    [InlineData("2026-11-30 1612 1 lighthouse.axchat")]
    [InlineData("..\\2026-11-30 1612 1.axchat")]
    [InlineData("2026-13-30 1612 1.axchat")]
    [InlineData("2026-11-30 1612 1.json")]
    public void A_name_that_is_no_kept_name_is_never_written_read_or_removed(string name)
    {
        Assert.False(KeptConversations.IsKeptName(name));
        Assert.NotNull(KeptConversations.Create(_temp.Path, name, Sample(DateTime.Now)));
        Assert.Empty(Directory.GetFiles(_temp.Path));
        Assert.Null(KeptConversations.Read(_temp.Path, name));
        Assert.NotNull(KeptConversations.Remove(_temp.Path, name));
    }

    [Fact]
    public void The_list_is_newest_first_by_its_date_and_first_words()
    {
        KeptConversations.Create(_temp.Path, "2026-11-29 0900 1.axchat", Sample(new DateTime(2026, 11, 29, 9, 0, 0)));
        KeptConversations.Create(_temp.Path, "2026-11-30 1612 1.axchat", Sample(new DateTime(2026, 11, 30, 16, 12, 0)) with { Turns = [new Turn(Role.User, "\n  First line\nsecond line"), new Turn(Role.Assistant, "A reply.")] });
        KeptConversations.Create(_temp.Path, "2026-11-30 1612 2.axchat", Sample(new DateTime(2026, 11, 30, 16, 12, 0)) with { Turns = [new Turn(Role.User, new string('x', 100)), new Turn(Role.Assistant, "A reply.")] });
        _temp.File("notes.txt", "not a conversation");

        var rows = KeptConversations.List(_temp.Path).Select(KeptConversations.Row).ToList();

        Assert.Equal(
        [
            "30 November 2026, 16:12: " + new string('x', KeptConversations.FirstWordsLength) + "...",
            "30 November 2026, 16:12: First line",
            "29 November 2026, 09:00: Name three colours of the lighthouse keeper's boat.",
        ], rows);
    }

    [Fact]
    public void A_version_this_build_does_not_read_is_no_conversation()
    {
        Assert.Null(KeptConversations.FromJson("""{"version":2,"turns":[]}"""));
        Assert.Null(KeptConversations.FromJson("""{"turns":[]}"""));
        Assert.Null(KeptConversations.FromJson("[1]"));
        Assert.NotNull(KeptConversations.FromJson("""{"version":1,"turns":[{"role":"system","text":"x"},{"role":"user","text":"kept"}]}"""));
        Assert.Equal([new Turn(Role.User, "kept")], KeptConversations.FromJson("""{"version":1,"turns":[{"role":"system","text":"x"},{"role":"user","text":"kept"}]}""")!.Turns);
    }

    [Theory]
    [InlineData(KeepFor.Week, new[] { "2026-11-01 1000 1.axchat", "2026-11-20 1000 1.axchat" })]
    [InlineData(KeepFor.Month, new[] { "2026-11-01 1000 1.axchat" })]
    [InlineData(KeepFor.Year, new string[0])]
    [InlineData(KeepFor.UntilRemoved, new string[0])]
    public void The_retention_removes_the_files_last_written_before_it_by_their_date(KeepFor keep, string[] expired)
    {
        var now = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
        (string, DateTime)[] files =
        [
            ("2026-11-01 1000 1.axchat", new DateTime(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc)),
            ("2026-11-20 1000 1.axchat", new DateTime(2026, 11, 21, 0, 0, 0, DateTimeKind.Utc)),
            ("2026-11-29 1000 1.axchat", new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc)),
            ("old notes.axchat", new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
        ];

        Assert.Equal(expired, KeptConversations.Expired(files, now, keep));
    }

    [Fact]
    public void The_removal_at_the_start_deletes_the_old_kept_files_alone_and_says_how_many()
    {
        var old = KeptConversations.NameOf(new DateTime(2026, 10, 1, 10, 0, 0), 1);
        var older = KeptConversations.NameOf(new DateTime(2026, 9, 1, 10, 0, 0), 1);
        var recent = KeptConversations.NameOf(new DateTime(2026, 11, 29, 10, 0, 0), 1);
        foreach (var name in new[] { old, older, recent })
        {
            KeptConversations.Create(_temp.Path, name, Sample(DateTime.Now));
        }

        var stranger = _temp.File("2026-01-01 notes.txt", "not ours");
        var now = DateTime.UtcNow;
        File.SetLastWriteTimeUtc(Path.Combine(_temp.Path, old), now.AddDays(-40));
        File.SetLastWriteTimeUtc(Path.Combine(_temp.Path, older), now.AddDays(-90));
        File.SetLastWriteTimeUtc(stranger, now.AddYears(-3));

        var removed = KeptConversations.RemoveExpired(_temp.Path, KeepFor.Month, now);

        Assert.Equal(2, removed);
        Assert.Equal([recent], KeptConversations.NamesIn(_temp.Path));
        Assert.True(File.Exists(stranger));
        Assert.Equal("2 kept conversations older than a month were removed", KeptConversations.RemovedWords(removed, KeepFor.Month));
        Assert.Equal("1 kept conversation older than a week was removed", KeptConversations.RemovedWords(1, KeepFor.Week));
    }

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

    [Fact]
    public void A_removal_deletes_the_file()
    {
        var name = KeptConversations.NameOf(DateTime.Now, 1);
        KeptConversations.Create(_temp.Path, name, Sample(DateTime.Now));

        Assert.Null(KeptConversations.Remove(_temp.Path, name));
        Assert.False(File.Exists(Path.Combine(_temp.Path, name)));
        Assert.NotNull(KeptConversations.Remove(_temp.Path, name));
    }

    [Fact]
    public void Keeping_is_off_at_first_for_a_month_and_kept_through_the_settings_file()
    {
        var path = Path.Combine(_temp.Path, "axChat.json");
        var fresh = ChatSettings.Load(path, out _);
        Assert.False(fresh.KeepConversations);
        Assert.Equal(KeepFor.Month, fresh.KeepConversationsFor);

        fresh.KeepConversations = true;
        fresh.KeepConversationsFor = KeepFor.UntilRemoved;
        fresh.Save(path);
        var text = File.ReadAllText(path);
        Assert.Contains("\"keepConversationsFor\": \"untilRemoved\"", text);

        var back = ChatSettings.Load(path, out _);
        Assert.True(back.KeepConversations);
        Assert.Equal(KeepFor.UntilRemoved, back.KeepConversationsFor);

        File.WriteAllText(path, """{"keepConversationsFor": 9}""");
        Assert.Equal(KeepFor.Month, ChatSettings.Load(path, out _).KeepConversationsFor);
    }

    [Fact]
    public void The_folder_is_axChats_own_in_the_users_documents_folder()
    {
        Assert.Equal(Path.Combine(AppPaths.UserFolder, "axChat", "conversations"), AppPaths.ChatConversationsFolder);
    }
}
