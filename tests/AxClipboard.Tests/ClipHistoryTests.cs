using AxClipboard.Core;

namespace AxClipboard.Tests;

/// <summary>The history (docs/axClipboard/SPEC.md CP-2.3, CP-2.5, CP-3), the key's selection as the search (CP-2.6), what a copy is kept for (CP-3.1) and the settings (CP-6.1).</summary>
[Trait("Holds", "secrets")]
public sealed class ClipHistoryTests
{
    [Fact]
    public void A_selection_is_searched_by_the_launch_sequences_line()
    {
        // CP-2.6: the key's selection becomes the search field's one line, as axOpen's does (AS-4.5).
        Assert.Equal("green pear", ClipHistory.SearchFrom("  green\tpear \r\nsecond line"));
        Assert.Equal(string.Empty, ClipHistory.SearchFrom(null));
        Assert.Equal(string.Empty, ClipHistory.SearchFrom(" \r\n\t "));
        Assert.Equal(new string('x', AxKit.Core.LaunchText.Longest), ClipHistory.SearchFrom(new string('x', 5000)));
        foreach (var selection in new[] { "a\nb", "\U0000202Ecalc\U0000200B", "a\U0000200Db" })
        {
            Assert.Equal(AxKit.Core.LaunchText.From(selection), ClipHistory.SearchFrom(selection));
        }
    }

    [Fact]
    public void A_copy_is_the_newest_and_a_copy_again_moves_it_to_the_top()
    {
        var history = new ClipHistory();
        history.Add("one");
        history.Add("two");
        history.Add("one");
        Assert.Equal(["one", "two"], history.Items.Select(item => item.Text));
    }

    [Fact]
    public void The_history_keeps_the_newest_two_hundred()
    {
        var history = new ClipHistory();
        for (var i = 0; i < ClipHistory.MaxItems + 5; i++)
        {
            history.Add($"item {i}");
        }

        Assert.Equal(ClipHistory.MaxItems, history.Items.Count);
        Assert.Equal($"item {ClipHistory.MaxItems + 4}", history.Items[0].Text);
        Assert.Equal("item 5", history.Items[^1].Text);
    }

    /// <summary>
    /// axKit Tools' door compares the change counter as well as the count: at the cap a copy leaves the count as it
    /// was, and the counter still moves; every add, removal and clearing counts.
    /// </summary>
    [Fact]
    public void Every_change_counts_even_when_the_count_stays()
    {
        var history = new ClipHistory();
        for (var i = 0; i < ClipHistory.MaxItems; i++)
        {
            history.Add($"item {i}");
        }

        var count = history.Items.Count;
        var changes = history.Changes;
        history.Add("a secret copied at the cap");
        Assert.Equal(count, history.Items.Count);
        Assert.Equal(changes + 1, history.Changes);

        // A copy again of the newest one leaves the count and the items as they were, and still counts: the door asks again.
        history.Add("a secret copied at the cap");
        Assert.Equal(changes + 2, history.Changes);
        history.Remove(history.Items[0]);
        Assert.Equal(changes + 3, history.Changes);
        history.Clear();
        Assert.Equal(changes + 4, history.Changes);
    }

    [Fact]
    public void A_label_is_the_first_line_with_text_squeezed_and_cut()
    {
        Assert.Equal("git status --porcelain", new ClipEntry("git status --porcelain").Label);
        Assert.Equal("First line, 3 lines", new ClipEntry("\r\n  First   line  \r\nsecond\r\nthird\r\n").Label);
        var long_ = new ClipEntry(new string('a', 200)).Label;
        Assert.Equal(ClipEntry.LabelLength + 1, long_.Length);
        Assert.EndsWith("…", long_);
        Assert.Equal(3, new ClipEntry("a\nb\nc\n").LineCount);
    }

    [Fact]
    public void Items_starting_with_the_first_word_come_first_then_newest_first()
    {
        var history = new ClipHistory();
        history.Add("token first");
        history.Add("my token");
        history.Add("mytoken");
        history.Add("token second");
        Assert.Equal(["token second", "token first", "my token", "mytoken"], history.Find("token").Select(item => item.Text));
    }

    [Fact]
    public void Typing_narrows_to_the_items_with_every_word_newest_first()
    {
        var history = new ClipHistory();
        history.Add("export TOKEN=abc");
        history.Add("git status");
        history.Add("Café au lait token");
        Assert.Equal(["Café au lait token", "export TOKEN=abc"], history.Find("token").Select(item => item.Text));
        Assert.Equal(["Café au lait token"], history.Find("cafe TOKEN").Select(item => item.Text));
        Assert.Equal(3, history.Find("  ").Count);
        Assert.Equal("Nothing in the clipboard history matches xyz", history.Nothing(" xyz "));
        Assert.Equal("git status, 2 of 3", ClipHistory.Spoken(history.Items[1], 1, 3));
        Assert.Equal("The clipboard history is empty", new ClipHistory().Nothing("x"));
    }

    [Fact]
    public void Remove_and_clear()
    {
        var history = new ClipHistory();
        history.Add("b");
        history.Add("a");
        Assert.Equal(["a", "b"], history.Items.Select(item => item.Text));
        history.Remove(history.Items[0]);
        Assert.Equal(["b"], history.Items.Select(item => item.Text));
        history.Clear();
        Assert.Empty(history.Items);
    }

    [Theory]
    [InlineData("text", false, null, false, true)]
    [InlineData("text", true, null, false, false)]
    [InlineData("text", false, 0, false, false)]
    [InlineData("text", false, 1, false, true)]
    [InlineData("text", false, null, true, false)]
    [InlineData("   ", false, null, false, false)]
    [InlineData("", false, null, false, false)]
    [InlineData(null, false, null, false, false)]
    public void A_copy_is_kept_unless_marked_paused_or_empty(string? text, bool excluded, int? historyValue, bool paused, bool kept) =>
        Assert.Equal(kept, ClipPolicy.Keeps(text, excluded, historyValue, paused));

    [Fact]
    public void A_copy_over_a_million_characters_is_not_kept() =>
        Assert.False(ClipPolicy.Keeps(new string('x', ClipPolicy.MaxLength + 1), false, null, false));

    /// <summary>
    /// CP-3.1, CP-3.3: the window reads a copy's marks and its text in three steps, so a password copied in between
    /// would otherwise be read with the marks of the copy before it. Read off the source, since the clipboard is the
    /// user's while the tests run: the sequence number is taken first and compared after the text is read, and a
    /// difference is read again as a held clipboard is, through the one local function; nothing is thrown to reach it.
    /// </summary>
    [Fact]
    public void The_marks_and_the_text_are_read_as_one_copy()
    {
        var source = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxClipboard", "ClipForm.cs"));
        var start = source.IndexOf("private void ReadClipboard(int attempt)", StringComparison.Ordinal);
        Assert.True(start >= 0, "ClipForm has ReadClipboard");
        var read = source[start..source.IndexOf("private void TogglePause()", start, StringComparison.Ordinal)].ReplaceLineEndings("\n");
        var taken = read.IndexOf("var sequence = PrivateClipboard.Sequence;", StringComparison.Ordinal);
        var marks = read.IndexOf("excluded = PrivateClipboard.HasExcludingFormat();", StringComparison.Ordinal);
        var history = read.IndexOf("historyValue = PrivateClipboard.FlagValue(ClipboardFormats.History, Handle);", StringComparison.Ordinal);
        var text = read.IndexOf("text = AxKit.Forms.AxClipboard.GetText();", StringComparison.Ordinal);
        var compared = read.IndexOf("if (PrivateClipboard.Sequence != sequence)", StringComparison.Ordinal);
        var again = compared < 0 ? -1 : read.IndexOf("ReadAgain();", compared, StringComparison.Ordinal);
        var kept = read.IndexOf("ClipPolicy.Keeps(", StringComparison.Ordinal);
        Assert.True(taken >= 0 && taken < marks && marks < history && history < text && text < compared && compared < again && again < kept,
            "ReadClipboard takes the sequence number, reads the marks, the history value and the text, and compares the number, reading again on a difference, before it keeps anything");
        // A difference reads again and keeps nothing of this read: without the return, a password copied in between
        // would be kept with the marks of the copy before it.
        Assert.Contains("        if (PrivateClipboard.Sequence != sequence)\n        {\n            ReadAgain();\n            return;\n        }\n", read, StringComparison.Ordinal);
        var add = read.IndexOf("_history.Add(", StringComparison.Ordinal);
        Assert.True(add > kept && read.IndexOf("_history.Add(", add + 1, StringComparison.Ordinal) < 0,
            "ReadClipboard adds to the history once, after ClipPolicy.Keeps");
        // The marks are read by the shared check alone, under the names written once in AxKit.Core, and the retry is
        // reached by a call, never by an exception thrown at itself.
        Assert.DoesNotContain("RegisterClipboardFormat", read, StringComparison.Ordinal);
        Assert.DoesNotContain("IsClipboardFormatAvailable", read, StringComparison.Ordinal);
        Assert.DoesNotContain("throw ", read, StringComparison.Ordinal);
        Assert.Contains("catch (ExternalException)", read, StringComparison.Ordinal);

        // The marks a private copy is given are the marks this policy keeps a copy out for, by the same names; and a
        // history value that is there and cannot be read is 0, which keeps the copy out.
        var marker = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "PrivateClipboard.cs"));
        Assert.Contains("foreach (var format in ClipboardFormats.Excluding)", marker, StringComparison.Ordinal);
        Assert.Contains("data.SetData(ClipboardFormats.History,", marker, StringComparison.Ordinal);
        Assert.Contains("HasExcludingFormat() => ClipboardFormats.Excluding.Any(", marker, StringComparison.Ordinal);
        Assert.Equal(["ExcludeClipboardContentFromMonitorProcessing", "Clipboard Viewer Ignore"], AxKit.Core.ClipboardFormats.Excluding);
        Assert.Equal("CanIncludeInClipboardHistory", AxKit.Core.ClipboardFormats.History);

        var unreadable = marker.IndexOf("if (pointer == 0)", StringComparison.Ordinal);
        Assert.True(unreadable >= 0 && marker.IndexOf("return 0;", unreadable, StringComparison.Ordinal) - unreadable < 60,
            "PrivateClipboard.FlagValue answers 0 for a value it cannot read");
        Assert.False(ClipPolicy.Keeps("text", excluded: false, historyValue: 0, paused: false));
    }

    /// <summary>
    /// CP-3.4, CP-6.1 (the maintainer's decision of 2026-12-03, CP-D5): the settings hold no history and no switch for
    /// one; whatever a change writes, the file holds none of the two members, and a new file says nothing at its start.
    /// </summary>
    [Fact]
    public void The_settings_hold_no_history()
    {
        using var temp = new TempFolder("axclipboard-tests");
        var path = Path.Combine(temp.Path, "axClipboard.json");
        var settings = ClipSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal("Ctrl+Shift+Comma", settings.HotkeyText);
        Assert.False(settings.KeptHistoryRemoved);
        Assert.True(settings.Change(path, changed => changed.FontSize = 12));
        var text = File.ReadAllText(path);
        Assert.Contains("fontSize", text, StringComparison.Ordinal);
        Assert.DoesNotContain("istory", text, StringComparison.Ordinal);
        Assert.Equal(["keepHistory", "protectedHistory", "history"], ClipSettings.RetiredMembers);
    }

    /// <summary>
    /// CP-3.4: the plain <c>history</c> a development build of 2026-10-23 wrote is retired too, removed at the first
    /// start without a word, and never written back.
    /// </summary>
    [Fact]
    public void A_plain_history_of_a_development_build_is_removed()
    {
        using var temp = new TempFolder("axclipboard-tests");
        var path = Path.Combine(temp.Path, "axClipboard.json");
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Alt+Shift+V", "history": [ { "text": "axkit plain", "copied": "2026-10-23T14:00:00" } ] }""");
        var settings = ClipSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.False(settings.KeptHistoryRemoved);
        var text = File.ReadAllText(path);
        Assert.DoesNotContain("axkit plain", text, StringComparison.Ordinal);
        Assert.DoesNotContain("istory", text, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Ctrl+Alt+Shift+V", settings.HotkeyText);
    }

    /// <summary>CP-D1: Windows+Alt+V, Ctrl+Shift+Semicolon (axTemplate's now) and Ctrl+Shift+Apostrophe, the former keys, are taken over to the new one and saved so; a key the user chose is kept.</summary>
    [Fact]
    public void A_file_with_the_retired_hotkey_is_taken_over_and_a_chosen_key_is_kept()
    {
        using var temp = new TempFolder("axclipboard-tests");
        var path = Path.Combine(temp.Path, "axClipboard.json");
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Shift+Semicolon" }""");
        Assert.Equal("Ctrl+Shift+Comma", ClipSettings.Load(path, out _).HotkeyText);
        // Ctrl+Shift+Apostrophe, a former key, axHelp's screenshot now.
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Shift+Apostrophe" }""");
        Assert.Equal("Ctrl+Shift+Comma", ClipSettings.Load(path, out _).HotkeyText);
        File.WriteAllText(path, """{ "hotkey": "Windows+Alt+V", "sayFirstMatch": false }""");
        var settings = ClipSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal("Ctrl+Shift+Comma", settings.HotkeyText);
        Assert.Equal(new AxKit.Core.Hotkey(AxKit.Core.Hotkey.Control | AxKit.Core.Hotkey.Shift, 0xBC), settings.Key);
        // Nothing else of the file changes.
        Assert.False(settings.SayFirstMatch);

        // Written so with the next change of the settings, of anything.
        Assert.True(settings.Change(path, _ => { }));
        // A plus sign may be written escaped, so only the key's name is looked for.
        var text = File.ReadAllText(path);
        Assert.Contains("Comma", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Alt", text, StringComparison.Ordinal);
        Assert.Equal("Ctrl+Shift+Comma", ClipSettings.Load(path, out _).HotkeyText);

        File.WriteAllText(path, """{ "hotkey": "Ctrl+Alt+Shift+V" }""");
        Assert.Equal("Ctrl+Alt+Shift+V", ClipSettings.Load(path, out _).HotkeyText);
        File.WriteAllText(path, """{ "hotkey": "Windows+Alt+C" }""");
        Assert.Equal("Windows+Alt+C", ClipSettings.Load(path, out _).HotkeyText);
    }

    /// <summary>
    /// CP-3.4 (the maintainer's decision of 2026-12-03, CP-D5): a file in which 5.10.0 kept the history loses both
    /// members and the copy beside it at the first start, the other settings kept, and the start says so once; the next
    /// start finds nothing and says nothing. A history that cannot be opened is removed the same way.
    /// </summary>
    [Theory]
    [InlineData("bm90IHByb3RlY3RlZA==")]
    [InlineData("not even base64")]
    public void A_file_with_a_kept_history_loses_it_and_says_so_once(string kept)
    {
        using var temp = new TempFolder("axclipboard-tests");
        var path = Path.Combine(temp.Path, "axClipboard.json");
        File.WriteAllText(path, $$"""{ "hotkey": "Ctrl+Alt+Shift+V", "sayFirstMatch": false, "keepHistory": true, "protectedHistory": "{{kept}}", "newer": 5 }""");
        File.WriteAllText(path + ".bad", """{ "keepHistory": true, "protectedHistory": "an older copy" }""");

        var settings = ClipSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.True(settings.KeptHistoryRemoved);
        Assert.Equal("The kept clipboard history was removed: axClipboard now keeps its history only while it runs.", ClipSettings.KeptHistoryRemovedText);
        var text = File.ReadAllText(path);
        Assert.DoesNotContain("keepHistory", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("protectedHistory", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(kept, text, StringComparison.Ordinal);
        Assert.False(File.Exists(path + ".bad"));
        // The other settings, and a member a newer version wrote, are as they were.
        Assert.Equal("Ctrl+Alt+Shift+V", settings.HotkeyText);
        Assert.False(settings.SayFirstMatch);
        Assert.Contains("\"newer\": 5", text, StringComparison.Ordinal);

        var next = ClipSettings.Load(path, out _);
        Assert.False(next.KeptHistoryRemoved);
        Assert.Equal(text, File.ReadAllText(path));
    }

    /// <summary>
    /// CP-3.4: a file without a kept history says nothing; one that holds only the switch (5.10.0 wrote it off, and an
    /// empty history as null) loses the members, and a copy that names only the switch is deleted, without a word.
    /// </summary>
    [Fact]
    public void A_file_without_a_kept_history_says_nothing()
    {
        using var temp = new TempFolder("axclipboard-tests");
        var path = Path.Combine(temp.Path, "axClipboard.json");
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Alt+Shift+V" }""");
        Assert.False(ClipSettings.Load(path, out _).KeptHistoryRemoved);
        Assert.Equal("""{ "hotkey": "Ctrl+Alt+Shift+V" }""", File.ReadAllText(path));

        foreach (var held in new[] { """{ "keepHistory": false, "protectedHistory": null }""", """{ "keepHistory": true, "protectedHistory": "" }""", """{ "KeepHistory": true }""" })
        {
            File.WriteAllText(path, held);
            File.WriteAllText(path + ".bad", """{ "KeepHistory": false }""");
            Assert.False(ClipSettings.Load(path, out _).KeptHistoryRemoved);
            Assert.DoesNotContain("istory", File.ReadAllText(path), StringComparison.OrdinalIgnoreCase);
            Assert.False(File.Exists(path + ".bad"));
        }
    }

    /// <summary>
    /// CP-3.4, bundle AX-5.3: a file that could not be read, as no JSON object or held by another program, is left as
    /// it is with its kept history, nothing is said, and the copy beside it is not deleted; the start after it, which
    /// reads the file, removes the history and says so.
    /// </summary>
    [Fact]
    public void An_unread_file_is_left()
    {
        using var temp = new TempFolder("axclipboard-tests");
        var path = Path.Combine(temp.Path, "axClipboard.json");
        const string Broken = """{ "keepHistory": true, "protectedHistory": "bm90IHByb3RlY3RlZA==" """;
        File.WriteAllText(path, Broken);
        var settings = ClipSettings.Load(path, out var error);
        Assert.True(AxKit.Core.SettingsFile.NotRead(error));
        Assert.False(settings.KeptHistoryRemoved);
        Assert.Equal(Broken, File.ReadAllText(path));
        // The bundle's copy of an unreadable file, made by the load, stays.
        Assert.True(File.Exists(path + ".bad"));

        const string Kept = """{ "keepHistory": true, "protectedHistory": "bm90IHByb3RlY3RlZA==" }""";
        File.WriteAllText(path, Kept);
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.False(ClipSettings.Load(path, out error).KeptHistoryRemoved);
            Assert.True(AxKit.Core.SettingsFile.NotRead(error));
        }

        Assert.Equal(Kept, File.ReadAllText(path));
        Assert.True(File.Exists(path + ".bad"));
        Assert.True(ClipSettings.Load(path, out _).KeptHistoryRemoved);
        Assert.DoesNotContain("istory", File.ReadAllText(path), StringComparison.OrdinalIgnoreCase);
        // The copy of the unread file, which held the history too, went with it.
        Assert.False(File.Exists(path + ".bad"));
    }

    /// <summary>
    /// CP-3.4: a removal that cannot be written (a read-only file) says nothing, deletes nothing, not even a copy that
    /// names the history, and is tried again at the next start.
    /// </summary>
    [Fact]
    public void A_removal_not_written_says_nothing_and_comes_again()
    {
        using var temp = new TempFolder("axclipboard-tests");
        var path = Path.Combine(temp.Path, "axClipboard.json");
        const string Kept = """{ "keepHistory": true, "protectedHistory": "bm90IHByb3RlY3RlZA==" }""";
        File.WriteAllText(path, Kept);
        File.WriteAllText(path + ".bad", Kept);
        File.SetAttributes(path, FileAttributes.ReadOnly);
        try
        {
            Assert.False(ClipSettings.Load(path, out _).KeptHistoryRemoved);
            Assert.Equal(Kept, File.ReadAllText(path));
            Assert.Equal(Kept, File.ReadAllText(path + ".bad"));
        }
        finally
        {
            File.SetAttributes(path, FileAttributes.Normal);
        }

        Assert.True(ClipSettings.Load(path, out _).KeptHistoryRemoved);
        Assert.False(File.Exists(path + ".bad"));
    }

    /// <summary>
    /// CP-3.4: Load is the one remover. After its own change was not written, a later change in the same run (the
    /// font here) leaves the two members in the file as it found them, so that the next start removes them and says
    /// so; the change itself is written.
    /// </summary>
    [Fact]
    public void A_later_change_leaves_the_members_for_the_next_start()
    {
        using var temp = new TempFolder("axclipboard-tests");
        var path = Path.Combine(temp.Path, "axClipboard.json");
        File.WriteAllText(path, """{ "keepHistory": true, "protectedHistory": "bm90IHByb3RlY3RlZA==" }""");
        File.SetAttributes(path, FileAttributes.ReadOnly);
        ClipSettings settings;
        try
        {
            settings = ClipSettings.Load(path, out _);
            Assert.False(settings.KeptHistoryRemoved);
        }
        finally
        {
            File.SetAttributes(path, FileAttributes.Normal);
        }

        Assert.True(settings.Change(path, changed => changed.FontSize = 12));
        var text = File.ReadAllText(path);
        Assert.Contains("fontSize", text, StringComparison.Ordinal);
        Assert.Contains("protectedHistory", text, StringComparison.Ordinal);
        Assert.Contains("bm90IHByb3RlY3RlZA==", text, StringComparison.Ordinal);

        var next = ClipSettings.Load(path, out _);
        Assert.True(next.KeptHistoryRemoved);
        Assert.Equal(12, next.FontSize);
        Assert.DoesNotContain("istory", File.ReadAllText(path), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// CP-3.4: the copy beside the file is judged by what it holds, at every load that read the file: one that names
    /// the kept history is deleted though the file holds none any more (a copy left from an earlier file that did not
    /// read), and the start says so; one that names no retired member is left.
    /// </summary>
    [Fact]
    public void A_copy_is_judged_by_what_it_holds()
    {
        using var temp = new TempFolder("axclipboard-tests");
        var path = Path.Combine(temp.Path, "axClipboard.json");
        const string Clean = """{ "hotkey": "Ctrl+Alt+Shift+V" }""";
        File.WriteAllText(path, Clean);
        File.WriteAllText(path + ".bad", """{ "keepHistory": true, "protectedHistory": "an older copy" """);
        Assert.True(ClipSettings.Load(path, out _).KeptHistoryRemoved);
        Assert.False(File.Exists(path + ".bad"));
        Assert.Equal(Clean, File.ReadAllText(path));

        // The plain history of a development build: deleted, without a word.
        File.WriteAllText(path + ".bad", """{ "history": [ { "text": "axkit plain" } ] }""");
        Assert.False(ClipSettings.Load(path, out _).KeptHistoryRemoved);
        Assert.False(File.Exists(path + ".bad"));

        // A copy that names no retired member is left, beside a file that held a history as beside one that did not.
        const string Other = """{ "hotkey": "Ctrl+Alt+Shift+V", "fontSize": "big" }""";
        File.WriteAllText(path + ".bad", Other);
        Assert.False(ClipSettings.Load(path, out _).KeptHistoryRemoved);
        Assert.Equal(Other, File.ReadAllText(path + ".bad"));
        File.WriteAllText(path, """{ "keepHistory": true, "protectedHistory": "bm90IHByb3RlY3RlZA==" }""");
        Assert.True(ClipSettings.Load(path, out _).KeptHistoryRemoved);
        Assert.Equal(Other, File.ReadAllText(path + ".bad"));
    }

    /// <summary>
    /// CP-3.4, bundle AX-5.3: since an unreadable file's copy never replaces an older one, a second copy has a second
    /// name (<c>.bad-…</c>). A file that held the kept history and did not read leaves such a copy beside a harmless
    /// older one; the next load that reads the file deletes the copy with the history, whatever its name, leaves the
    /// harmless one, and says that the kept history is gone.
    /// </summary>
    [Fact]
    public void A_copy_under_a_second_name_that_holds_the_history_is_deleted_too()
    {
        using var temp = new TempFolder("axclipboard-tests");
        var path = Path.Combine(temp.Path, "axClipboard.json");
        const string Other = """{ "hotkey": "Ctrl+Alt+Shift+V", "fontSize": "big" }""";
        File.WriteAllText(path + ".bad", Other);
        File.SetLastWriteTimeUtc(path + ".bad", DateTime.UtcNow.AddDays(-2));

        // The file does not read at all (no closing brace) and holds the history: the load copies it under a second
        // name and, having read nothing, deletes nothing.
        File.WriteAllText(path, """{ "keepHistory": true, "protectedHistory": "bm90IHByb3RlY3RlZA==" """);
        ClipSettings.Load(path, out var error);
        Assert.True(AxKit.Core.SettingsFile.NotRead(error));
        var second = Assert.Single(AxKit.Core.SettingsFile.BadCopies(path), copy => copy != path + ".bad");
        Assert.StartsWith(path + ".bad-", second, StringComparison.Ordinal);
        Assert.Contains("protectedHistory", File.ReadAllText(second), StringComparison.Ordinal);

        // The file put right by hand: the load reads it, and the copy that holds the history goes.
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Alt+Shift+V" }""");
        Assert.True(ClipSettings.Load(path, out _).KeptHistoryRemoved);
        Assert.False(File.Exists(second));
        Assert.Equal(Other, File.ReadAllText(path + ".bad"));
        Assert.Equal([path + ".bad"], AxKit.Core.SettingsFile.BadCopies(path));
    }

    /// <summary>
    /// CP-3.4: a copy that cannot be deleted (another program holds it) keeps the sentence back, since a kept history
    /// is still on the disk; the next start deletes it and says it then.
    /// </summary>
    [Fact]
    public void A_copy_held_open_is_deleted_at_the_next_start()
    {
        using var temp = new TempFolder("axclipboard-tests");
        var path = Path.Combine(temp.Path, "axClipboard.json");
        File.WriteAllText(path, """{ "keepHistory": true, "protectedHistory": "bm90IHByb3RlY3RlZA==" }""");
        File.WriteAllText(path + ".bad", """{ "keepHistory": true, "protectedHistory": "an older copy" }""");
        using (new FileStream(path + ".bad", FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.False(ClipSettings.Load(path, out _).KeptHistoryRemoved);
            Assert.DoesNotContain("istory", File.ReadAllText(path), StringComparison.OrdinalIgnoreCase);
            Assert.True(File.Exists(path + ".bad"));
        }

        Assert.True(ClipSettings.Load(path, out _).KeptHistoryRemoved);
        Assert.False(File.Exists(path + ".bad"));
    }

    /// <summary>
    /// CP-3.4: a file read in part (bundle AX-5.3) that holds the kept history. The load makes the copy, the removal
    /// writes the file without the values that did not read, and the copy, which holds the history, is deleted: the
    /// error names the values and no copy, and the history is in neither file.
    /// </summary>
    [Fact]
    public void A_partly_read_file_loses_its_copy_and_the_error_names_none()
    {
        using var temp = new TempFolder("axclipboard-tests");
        var path = Path.Combine(temp.Path, "axClipboard.json");
        File.WriteAllText(path, """{ "fontSize": "big", "hotkey": "Ctrl+Alt+Shift+V", "keepHistory": true, "protectedHistory": "bm90IHByb3RlY3RlZA==" }""");
        var settings = ClipSettings.Load(path, out var error);
        Assert.NotNull(error);
        Assert.False(AxKit.Core.SettingsFile.NotRead(error));
        Assert.Contains("fontSize", error, StringComparison.Ordinal);
        Assert.DoesNotContain("A copy is kept", error, StringComparison.Ordinal);
        Assert.DoesNotContain(".bad", error, StringComparison.Ordinal);
        Assert.True(settings.KeptHistoryRemoved);
        Assert.False(File.Exists(path + ".bad"));
        Assert.DoesNotContain("istory", File.ReadAllText(path), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Ctrl+Alt+Shift+V", settings.HotkeyText);
    }
}
