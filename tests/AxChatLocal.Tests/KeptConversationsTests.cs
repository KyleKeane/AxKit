using AxChatLocal.Core;
using AxKit.Core;
using AxKit.TestShared;

namespace AxChatLocal.Tests;

/// <summary>
/// The kept conversations (<see cref="KeptConversations"/>, SPEC.md CH-5.3; local-system.md D1, D4): a kept file
/// encrypted whole for the Windows account, holding no plain text of a turn or of its connection's name, read back
/// equal; its name the date, the time and a number, never a word of the conversation, taken only where no file has
/// it; a rewrite that never makes a removed file again; the list read newest first by its date and first words; the
/// retention's removal by the date a file was last written, which touches nothing but kept files and their leftover
/// temporary files; the settings that turn it on (off at first) and say how long (a month at first).
/// </summary>
[Trait("Holds", "user-data")]
[Trait("Holds", "user-privacy")]
public sealed class KeptConversationsTests : IDisposable
{
    private readonly TempFolder _temp = new("axChatLocal");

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
        // Each of these holds a character that the protected text, base64, never has (a space, a dot, a hyphen, a
        // quotation mark): a bare word such as "turns" turned up by chance in the random letters once (2026-12-21,
        // "turNs"), and failed a commit that touched nothing here.
        foreach (var words in new[] { "the lighthouse", "a whisker", "Orange, ", "qwen2.5-0.5b", "llama.cpp", "Work model", "\"turns\"", "\"assistant\"" })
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
        var name = "2026-11-30 1612 1.axchatlocal";
        _temp.File(name, UserSecret.Protect(KeptConversations.ToJson(Sample(new DateTime(2026, 11, 30, 16, 12, 0)))));

        Assert.Null(KeptConversations.Read(_temp.Path, name));
    }

    [Fact]
    public void Two_windows_never_take_one_name()
    {
        var started = new DateTime(2026, 11, 30, 17, 0, 0);

        var first = KeptConversations.WriteNew(_temp.Path, started, Sample(started));
        var second = KeptConversations.WriteNew(_temp.Path, started, Sample(started));

        Assert.Equal("2026-11-30 1700 1.axchatlocal", first.Name);
        Assert.Equal("2026-11-30 1700 2.axchatlocal", second.Name);
        Assert.Null(first.Problem ?? second.Problem);
        // A name whose file came meanwhile is never written over.
        Assert.Equal(KeptConversations.TakenWords, KeptConversations.Create(_temp.Path, "2026-11-30 1700 1.axchatlocal", Sample(started)));
    }

    [Fact]
    public void A_rewrite_never_makes_a_file_that_is_gone_again()
    {
        // Removed in another window, outside axChatLocal, or for its age: the next write says so and makes nothing.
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
        // line of axChatLocal's carries an exception's words, a write's reason or a path.
        var root = SourceTexts.RepositoryRoot();
        var found = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "src", "AxChatLocal"), "*.cs"))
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
        var name = "2026-11-30 1612 1.axchatlocal";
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

        Assert.Equal("2026-11-30 1612 1.axchatlocal", KeptConversations.NameOf(started, 1));
        Assert.Equal("2026-11-30 1612 3.axchatlocal", KeptConversations.NameOf(started, 3));
        Assert.Equal(new DateTime(2026, 11, 30, 16, 12, 0), KeptConversations.StartedOf("2026-11-30 1612 2.axchatlocal"));
    }

    [Theory]
    [InlineData("2026-11-30 1612 ١.axchatlocal")]
    [InlineData("٢٠٢٦-11-30 1612 1.axchatlocal")]
    [InlineData("2026-11-30 ١٦١٢ 1.axchatlocal")]
    public void A_name_with_digits_other_than_ascii_is_no_kept_name(string name)
    {
        Assert.False(KeptConversations.IsKeptName(name));
    }

    [Theory]
    [InlineData("Name three colours.axchatlocal")]
    [InlineData("2026-11-30 1612 1 lighthouse.axchatlocal")]
    [InlineData("..\\2026-11-30 1612 1.axchatlocal")]
    [InlineData("2026-13-30 1612 1.axchatlocal")]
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
        KeptConversations.Create(_temp.Path, "2026-11-29 0900 1.axchatlocal", Sample(new DateTime(2026, 11, 29, 9, 0, 0)));
        KeptConversations.Create(_temp.Path, "2026-11-30 1612 1.axchatlocal", Sample(new DateTime(2026, 11, 30, 16, 12, 0)) with { Turns = [new Turn(Role.User, "\n  First line\nsecond line"), new Turn(Role.Assistant, "A reply.")] });
        KeptConversations.Create(_temp.Path, "2026-11-30 1612 2.axchatlocal", Sample(new DateTime(2026, 11, 30, 16, 12, 0)) with { Turns = [new Turn(Role.User, new string('x', 100)), new Turn(Role.Assistant, "A reply.")] });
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
    [InlineData(KeepFor.Week, new[] { "2026-11-01 1000 1.axchatlocal", "2026-11-20 1000 1.axchatlocal" })]
    [InlineData(KeepFor.Month, new[] { "2026-11-01 1000 1.axchatlocal" })]
    [InlineData(KeepFor.Year, new string[0])]
    [InlineData(KeepFor.UntilRemoved, new string[0])]
    public void The_retention_removes_the_files_last_written_before_it_by_their_date(KeepFor keep, string[] expired)
    {
        var now = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
        (string, DateTime)[] files =
        [
            ("2026-11-01 1000 1.axchatlocal", new DateTime(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc)),
            ("2026-11-20 1000 1.axchatlocal", new DateTime(2026, 11, 21, 0, 0, 0, DateTimeKind.Utc)),
            ("2026-11-29 1000 1.axchatlocal", new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc)),
            ("old notes.axchatlocal", new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
        ];

        Assert.Equal(expired, KeptConversations.Expired(files, now, keep, loadError: null));
    }

    [Theory]
    [InlineData(KeepFor.Week)]
    [InlineData(KeepFor.Month)]
    public void After_a_load_that_did_not_read_the_retention_nothing_is_removed_by_age(KeepFor keep)
    {
        // The settings file held at the start, or damaged, gives the default retention, a month, which would delete
        // what the user's year or until removed keeps; a file read but for the retention gives it at its default too.
        // Nothing is removed then; the file's own value at the first start that reads it. Another value not read does
        // not hold the removal (bundle AX-5.3): it stays unread until the file is mended, and the retention that read
        // is the user's own.
        var now = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
        (string, DateTime)[] files =
        [
            ("2026-11-01 1000 1.axchatlocal", new DateTime(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc)),
            ("2026-11-20 1000 1.axchatlocal", new DateTime(2026, 11, 21, 0, 0, 0, DateTimeKind.Utc)),
        ];
        var notRead = @"C:\x\axChatLocal.json: The process cannot access the file because it is being used by another process.";
        var partly = $@"C:\x\axChatLocal.json: {SettingsFile.NotUnderstood}: keepConversationsFor.";

        Assert.Empty(KeptConversations.Expired(files, now, keep, notRead));
        Assert.Empty(KeptConversations.Expired(files, now, keep, partly));
        Assert.NotEmpty(KeptConversations.Expired(files, now, keep, loadError: null));
        var another = $@"C:\x\axChatLocal.json: {SettingsFile.NotUnderstood}: fontSize. A copy is kept as C:\x\axChatLocal.json.bad.";
        Assert.Equal(KeptConversations.Expired(files, now, keep, loadError: null), KeptConversations.Expired(files, now, keep, another));
    }

    [Fact]
    public void A_settings_file_held_at_the_start_removes_no_kept_file_and_the_files_own_retention_does()
    {
        // The whole path of the start's removal: the settings as a window loads them, then the removal with the load's error.
        var folder = Path.Combine(_temp.Path, "conversations");
        Directory.CreateDirectory(folder);
        var old = KeptConversations.NameOf(new DateTime(2026, 6, 1, 10, 0, 0), 1);
        KeptConversations.Create(folder, old, Sample(DateTime.Now));
        var now = DateTime.UtcNow;
        File.SetLastWriteTimeUtc(Path.Combine(folder, old), now.AddDays(-90));
        var path = _temp.File("axChatLocal.json", """{ "keepConversations": true, "keepConversationsFor": "year" }""");

        ChatSettings held;
        string? error;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            held = ChatSettings.Load(path, out error);
        }

        Assert.True(SettingsFile.NotRead(error));
        Assert.Equal(KeepFor.Month, held.KeepConversationsFor);
        Assert.Equal(0, KeptConversations.RemoveExpired(folder, held.KeepConversationsFor, error, now));
        Assert.Equal([old], KeptConversations.NamesIn(folder));

        // Read, the file's own value keeps the file of 90 days; a month from the file removes it.
        var read = ChatSettings.Load(path, out var none);
        Assert.Null(none);
        Assert.Equal(KeepFor.Year, read.KeepConversationsFor);
        Assert.Equal(0, KeptConversations.RemoveExpired(folder, read.KeepConversationsFor, none, now));
        File.WriteAllText(path, """{ "keepConversations": true, "keepConversationsFor": "month" }""");
        var month = ChatSettings.Load(path, out var noneAgain);
        Assert.Equal(1, KeptConversations.RemoveExpired(folder, month.KeepConversationsFor, noneAgain, now));
        Assert.Empty(KeptConversations.NamesIn(folder));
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

        var removed = KeptConversations.RemoveExpired(_temp.Path, KeepFor.Month, null, now);

        Assert.Equal(2, removed);
        Assert.Equal([recent], KeptConversations.NamesIn(_temp.Path));
        Assert.True(File.Exists(stranger));
        Assert.Equal("2 kept conversations older than a month were removed", KeptConversations.RemovedWords(removed, KeepFor.Month));
        Assert.Equal("1 kept conversation older than a week was removed", KeptConversations.RemovedWords(1, KeepFor.Week));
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
    public void A_kept_file_has_one_temporary_file_which_a_write_writes_over_and_a_removal_takes_with_it()
    {
        // A write that ended in the middle leaves the conversation, encrypted, beside its file, under the file's one
        // temporary name: the next write writes over it, and a removal takes it along.
        var name = KeptConversations.NameOf(new DateTime(2026, 11, 29, 10, 0, 0), 1);
        var other = KeptConversations.NameOf(new DateTime(2026, 11, 29, 10, 0, 0), 2);
        KeptConversations.Create(_temp.Path, name, Sample(DateTime.Now));
        KeptConversations.Create(_temp.Path, other, Sample(DateTime.Now));
        Assert.Equal(Path.Combine(_temp.Path, name) + ".tmp", KeptConversations.TemporaryOf(Path.Combine(_temp.Path, name)));
        var mine = _temp.File(name + ".tmp", "left by a write that ended in the middle");
        var others = _temp.File(other + ".tmp", "x");
        var stranger = _temp.File("notes.tmp", "x");

        Assert.Null(KeptConversations.Rewrite(_temp.Path, name, Sample(DateTime.Now)));
        Assert.False(File.Exists(mine));
        Assert.NotNull(KeptConversations.Read(_temp.Path, name));

        _temp.File(name + ".tmp", "left again");
        Assert.Null(KeptConversations.Remove(_temp.Path, name));
        Assert.False(File.Exists(mine));
        Assert.True(File.Exists(others) && File.Exists(stranger));
        Assert.Equal([other], KeptConversations.NamesIn(_temp.Path));

        // A file gone already (removed in another window): what its write left goes all the same.
        var late = _temp.File(name + ".tmp", "x");
        Assert.Equal("it is gone already", KeptConversations.Remove(_temp.Path, name));
        Assert.False(File.Exists(late));
    }

    [Fact]
    public void Of_two_saves_of_one_conversation_at_the_same_instant_one_can_fail_and_says_so()
    {
        // CH-5.3: while one window's write holds the file's one temporary file, another window's save of the same
        // conversation fails with the system's words, and the kept file stays whole.
        var name = KeptConversations.NameOf(new DateTime(2026, 11, 29, 10, 0, 0), 1);
        KeptConversations.Create(_temp.Path, name, Sample(DateTime.Now));
        var path = Path.Combine(_temp.Path, name);
        using (new FileStream(KeptConversations.TemporaryOf(path), FileMode.Create, FileAccess.Write, FileShare.None))
        {
            var problem = KeptConversations.Rewrite(_temp.Path, name, Sample(DateTime.Now));
            Assert.False(string.IsNullOrEmpty(problem));
            Assert.NotEqual(KeptConversations.GoneWords, problem);
        }

        Assert.NotNull(KeptConversations.Read(_temp.Path, name));
        Assert.Null(KeptConversations.Rewrite(_temp.Path, name, Sample(DateTime.Now)));
    }

    [Fact]
    public void Keeping_is_off_at_first_for_a_month_and_kept_through_the_settings_file()
    {
        var path = Path.Combine(_temp.Path, "axChatLocal.json");
        var fresh = ChatSettings.Load(path, out _);
        Assert.False(fresh.KeepConversations);
        Assert.Equal(KeepFor.Month, fresh.KeepConversationsFor);

        Assert.True(fresh.Change(path, changed =>
        {
            var chat = (ChatSettings)changed;
            chat.KeepConversations = true;
            chat.KeepConversationsFor = KeepFor.UntilRemoved;
        }));
        var text = File.ReadAllText(path);
        Assert.Contains("\"keepConversationsFor\": \"untilRemoved\"", text);

        var back = ChatSettings.Load(path, out _);
        Assert.True(back.KeepConversations);
        Assert.Equal(KeepFor.UntilRemoved, back.KeepConversationsFor);

        // A number of no kind, and a name this version lacks, read without the reader's error: the load names each as a
        // value not understood, so that nothing is removed by age at that start, and makes it until removed, the value
        // that deletes nothing.
        foreach (var notUnderstood in new[] { "9", "\"fortnight\"", "true" })
        {
            File.WriteAllText(path, $$"""{"keepConversationsFor": {{notUnderstood}}, "keepConversations": true}""");
            var loaded = ChatSettings.Load(path, out var error);
            Assert.Equal(KeepFor.UntilRemoved, loaded.KeepConversationsFor);
            Assert.True(loaded.KeepConversations);
            Assert.Equal($"{path}: {SettingsFile.NotUnderstood}: keepConversationsFor.", error);
            Assert.Equal(SettingsFile.PartlyReadHeading, SettingsFile.Heading(error!));
            Assert.False(KeptConversations.RetentionRead(error));
        }

        // The name in another case and the number of a known value are understood.
        File.WriteAllText(path, """{"keepConversationsFor": "YEAR"}""");
        Assert.Equal(KeepFor.Year, ChatSettings.Load(path, out var cased).KeepConversationsFor);
        Assert.Null(cased);
        File.WriteAllText(path, """{"keepConversationsFor": 0}""");
        Assert.Equal(KeepFor.Week, ChatSettings.Load(path, out var numbered).KeepConversationsFor);
        Assert.Null(numbered);
    }

    /// <summary>
    /// After a load that did not understand the retention, the window's next change (or its close) writes the file;
    /// what it writes back is until removed, never a month, so the next start, which reads the file whole, removes
    /// nothing by age.
    /// </summary>
    [Fact]
    public void A_retention_not_understood_is_written_back_as_until_removed_never_a_month()
    {
        foreach (var notUnderstood in new[] { "9", "\"fortnight\"" })
        {
            var path = Path.Combine(_temp.Path, "axChatLocal.json");
            File.WriteAllText(path, $$"""{"keepConversationsFor": {{notUnderstood}}, "keepConversations": true}""");
            var window = ChatSettings.Load(path, out var error);
            Assert.NotNull(error);
            Assert.True(window.Change(path, changed => ((ChatSettings)changed).AnnounceDone = false));

            var text = File.ReadAllText(path);
            Assert.Contains("\"keepConversationsFor\": \"untilRemoved\"", text);
            Assert.DoesNotContain("\"month\"", text);
            var next = ChatSettings.Load(path, out var nextError);
            Assert.Null(nextError);
            Assert.Equal(KeepFor.UntilRemoved, next.KeepConversationsFor);
            Assert.Empty(KeptConversations.Expired([("2020-01-01 1000 1.axchatlocal", new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc))], DateTime.UtcNow, next.KeepConversationsFor, nextError));
        }
    }

    [Fact]
    public void The_folder_is_axChatLocals_own_in_the_users_documents_folder()
    {
        Assert.Equal(Path.Combine(AppPaths.UserFolder, "axChatLocal", "conversations"), AppPaths.ChatConversationsFolder);
    }
}
