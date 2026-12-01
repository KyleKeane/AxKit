using AxChat.Core;
using AxKit.Core;
using AxKit.TestShared;

namespace AxChat.Tests;

/// <summary>
/// The kept conversations (<see cref="KeptConversations"/>, SPEC.md CH-5.3; local-system.md D1, D4): a kept file
/// encrypted for the Windows account, holding no plain text of a turn, read back equal; its name the date, the time
/// and a number, never a word of the conversation; the list read newest first by its date and first words; the
/// retention's removal by the date a file was last written, which touches nothing but kept files; the settings that
/// turn it on (off at first) and say how long (a month at first).
/// </summary>
public sealed class KeptConversationsTests : IDisposable
{
    private readonly TempFolder _temp = new("axChat");

    public void Dispose() => _temp.Dispose();

    private static KeptConversation Sample(DateTime started) => new(started, "bWFyayBvZiB0aGUgc2VydmVy", "llama.cpp server", "qwen2.5-0.5b-instruct-q4_k_m.gguf",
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
        var name = KeptConversations.NameFor(conversation.Started, []);

        Assert.Null(KeptConversations.Create(_temp.Path, name, conversation));

        var raw = File.ReadAllText(Path.Combine(_temp.Path, name));
        foreach (var words in new[] { "lighthouse", "whisker", "Orange", "qwen", "llama.cpp", "127.0.0.1", "turns", "assistant" })
        {
            Assert.DoesNotContain(words, raw, StringComparison.OrdinalIgnoreCase);
        }

        // The text is Windows' protection of the JSON, which only this account can undo.
        Assert.NotNull(UserSecret.Unprotect(raw, KeptConversations.Purpose));
        var back = KeptConversations.Read(_temp.Path, name);
        Assert.NotNull(back);
        Assert.Equal(conversation.Started, back.Started);
        Assert.Equal((conversation.Server, conversation.Dialect, conversation.Model), (back.Server, back.Dialect, back.Model));
        Assert.Equal(conversation.Turns, back.Turns);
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

        Assert.Equal("2026-11-30 1612 1.axchat", KeptConversations.NameFor(started, []));
        Assert.Equal("2026-11-30 1612 3.axchat", KeptConversations.NameFor(started, ["2026-11-30 1612 1.axchat", "2026-11-30 1612 2.axchat", "2026-11-30 1613 3.axchat"]));
        Assert.Equal(new DateTime(2026, 11, 30, 16, 12, 0), KeptConversations.StartedOf("2026-11-30 1612 2.axchat"));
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
        var old = KeptConversations.NameFor(new DateTime(2026, 10, 1, 10, 0, 0), []);
        var older = KeptConversations.NameFor(new DateTime(2026, 9, 1, 10, 0, 0), []);
        var recent = KeptConversations.NameFor(new DateTime(2026, 11, 29, 10, 0, 0), []);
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
    public void A_removal_deletes_the_file()
    {
        var name = KeptConversations.NameFor(DateTime.Now, []);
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
