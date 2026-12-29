using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The bundle's one update switch (docs/axKit/SPEC.md AX-3.1): on by default, off when any app of before had turned it off.</summary>
public sealed class BundleSettingsTests
{
    [Fact]
    public void Without_the_file_the_switch_follows_the_apps_of_before()
    {
        Assert.True(BundleSettings.FromApps([]));
        Assert.True(BundleSettings.FromApps([null, "{\"checkForUpdates\": true}", "{}"]));
        Assert.False(BundleSettings.FromApps(["{\"checkForUpdates\": true}", "{\"fontSize\": 12, \"checkForUpdates\": false}"]));
        // A file that does not read decides nothing.
        Assert.True(BundleSettings.FromApps(["not json", "[1, 2]"]));
    }

    /// <summary>
    /// Rule 8: every released user's update check is still in an app's own file, and one who refused it in axClaude has
    /// it in axClaude.json, while axChatCloud.json is there only once that window has started. So the files read are
    /// every app's under its name and under every name it had.
    /// </summary>
    [Fact]
    public void The_apps_files_of_before_include_the_former_names()
    {
        var names = BundleSettings.AppFileNames().ToList();
        Assert.Contains("axChatCloud", names);
        Assert.Contains("axClaude", names);
        Assert.Contains("axDescribe", names);
        foreach (var app in Dispatch.Apps)
        {
            Assert.Contains(app.Name, names);
            Assert.All(Dispatch.FormerNamesOf(app), former => Assert.Contains(former, names));
        }

        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void The_file_once_written_is_what_counts()
    {
        using var temp = new TempFolder("bundle-settings-tests");
        var path = Path.Combine(temp.Path, "bundle.json");
        Assert.False(BundleSettings.Read(path, () => ["{\"checkForUpdates\": false}"]).CheckForUpdates);

        // The first change of another switch writes the update check the apps of before gave.
        Assert.True(BundleSettings.Change(path, () => ["{\"checkForUpdates\": false}"], settings => settings.KeepEventLog = true));
        Assert.False(BundleSettings.Read(path, () => []).CheckForUpdates);

        Assert.True(BundleSettings.Change(path, () => [], settings => settings.CheckForUpdates = true));
        Assert.True(BundleSettings.Read(path, () => ["{\"checkForUpdates\": false}"]).CheckForUpdates);
    }

    [Fact]
    public void A_file_that_does_not_read_gives_no_update_check_for_that_run()
    {
        // The default is on, so a damaged or held file would otherwise bring back a check the user had turned off.
        using var temp = new TempFolder("bundle-settings-tests");
        var path = temp.File("bundle.json", "{ \"checkForUpdates\": false }");
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.False(BundleSettings.Read(path, () => []).CheckForUpdates);
        }

        var damaged = temp.File(Path.Combine("damaged", "bundle.json"), "{ not json");
        Assert.False(BundleSettings.Read(damaged, () => []).CheckForUpdates);

        // One value that does not read: the rest is the file's, and the check stays off, through a change of the other switch too.
        var partly = temp.File(Path.Combine("partly", "bundle.json"), "{ \"checkForUpdates\": \"no\", \"keepEventLog\": true }");
        var read = BundleSettings.Read(partly, () => []);
        Assert.False(read.CheckForUpdates);
        Assert.True(read.KeepEventLog);
        Assert.True(BundleSettings.Change(partly, () => [], settings => settings.KeepEventLog = false));
        Assert.False(BundleSettings.Read(partly, () => []).CheckForUpdates);
        // The value that did not read stays in the file as it was (AX-5.3): the off the change began with is no setting it made.
        Assert.Equal("\"no\"", System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(partly))!["checkForUpdates"]!.ToJsonString());
        // Turning the switch on is a change of that very setting, which replaces it.
        Assert.True(BundleSettings.Change(partly, () => [], settings => settings.CheckForUpdates = true));
        Assert.True(BundleSettings.Read(partly, () => []).CheckForUpdates);

        // A file that reads is what it says.
        var whole = temp.File(Path.Combine("whole", "bundle.json"), "{ \"checkForUpdates\": true }");
        Assert.True(BundleSettings.Read(whole, () => []).CheckForUpdates);
    }

    /// <summary>
    /// AX-3.1, AX-5.3: the check is held by its own switch alone. Another value that did not read stays unread until the
    /// file is mended, so it must not keep the user's own switch off: turned on, it reads on, as the menu then shows it.
    /// </summary>
    [Fact]
    public void Another_value_not_read_leaves_the_users_own_switch_as_it_is()
    {
        using var temp = new TempFolder("bundle-settings-tests");
        var path = temp.File("bundle.json", "{ \"checkForUpdates\": false, \"keepEventLog\": \"maybe\" }");
        Assert.False(BundleSettings.Read(path, () => []).CheckForUpdates);
        Assert.True(BundleSettings.Change(path, () => [], settings => settings.CheckForUpdates = true));
        Assert.True(BundleSettings.Read(path, () => []).CheckForUpdates);
        Assert.Equal("\"maybe\"", System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!["keepEventLog"]!.ToJsonString());

        // The switch itself not read is off, with the other value not read beside it too.
        var both = temp.File(Path.Combine("both", "bundle.json"), "{ \"checkForUpdates\": \"yes\", \"keepEventLog\": \"maybe\" }");
        Assert.False(BundleSettings.Read(both, () => []).CheckForUpdates);
    }

    /// <summary>
    /// docs/axKit/mcp.md MC-7: bundle.json holds no window place, the one change a run through axKit Tools may write, so
    /// a change in such a run is refused before anything is read or written, a file made from the apps' files least of all.
    /// </summary>
    [Theory]
    [InlineData(ToolRunState.Unasked)]
    [InlineData(ToolRunState.Allowed)]
    public void A_change_in_a_run_through_the_tools_is_refused_before_anything_is_written(ToolRunState state)
    {
        using var temp = new TempFolder("bundle-settings-tests");
        var missing = Path.Combine(temp.Path, "bundle.json");
        Assert.False(ToolScope.Run(new ToolRun(state, "Claude", null), () => BundleSettings.Change(missing, () => ["{\"checkForUpdates\": false}"], settings => { })));
        Assert.False(File.Exists(missing));

        var path = temp.File(Path.Combine("there", "bundle.json"), "{ \"checkForUpdates\": true }");
        Assert.False(ToolScope.Run(new ToolRun(state, "Claude", null), () => BundleSettings.Change(path, () => [], settings => { })));
        Assert.Equal("{ \"checkForUpdates\": true }", File.ReadAllText(path));

        // The word said before a question is a setting like any other: a run through axKit Tools writes none of it.
        Assert.False(ToolScope.Run(new ToolRun(state, "Claude", null), () => BundleSettings.Change(path, () => [], settings => settings.QuestionWord = "Look")));
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(path));
    }

    /// <summary>The word said before a question (<see cref="BundleSettings.QuestionWord"/>): "Attention" until the user changes it, whatever is wrong with the file.</summary>
    [Fact]
    public void The_word_before_a_question_is_the_default_without_a_file_or_with_one_that_does_not_read()
    {
        using var temp = new TempFolder("bundle-settings-tests");
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(Path.Combine(temp.Path, "missing", "bundle.json")));
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(temp.File(Path.Combine("other", "bundle.json"), "{ \"keepEventLog\": true }")));
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(temp.File(Path.Combine("damaged", "bundle.json"), "{ not json")));
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(temp.File(Path.Combine("number", "bundle.json"), $"{{ \"{BundleSettings.QuestionWordMember}\": 12 }}")));
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(temp.File(Path.Combine("null", "bundle.json"), $"{{ \"{BundleSettings.QuestionWordMember}\": null }}")));
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(temp.File(Path.Combine("former-number", "bundle.json"), $"{{ \"{BundleSettings.FormerQuestionWordMember}\": 12 }}")));
        var held = temp.File(Path.Combine("held", "bundle.json"), $"{{ \"{BundleSettings.QuestionWordMember}\": \"Look\" }}");
        using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(held));
        }
    }

    [Fact]
    public void The_word_before_a_question_is_saved_read_cleaned_and_may_be_empty()
    {
        using var temp = new TempFolder("bundle-settings-tests");
        var path = Path.Combine(temp.Path, "bundle.json");
        Assert.True(BundleSettings.Change(path, () => [], settings => settings.QuestionWord = "Look"));
        Assert.Equal("Look", BundleSettings.ReadQuestionWord(path));
        // Another switch changed keeps the word.
        Assert.True(BundleSettings.Change(path, () => [], settings => settings.KeepEventLog = true));
        Assert.Equal("Look", BundleSettings.ReadQuestionWord(path));

        // Empty is the user's own: the kind alone, never the default again.
        Assert.True(BundleSettings.Change(path, () => [], settings => settings.QuestionWord = string.Empty));
        Assert.Equal(string.Empty, BundleSettings.ReadQuestionWord(path));

        // What a hand in the file wrote is read as the window would save it.
        var written = temp.File(Path.Combine("written", "bundle.json"), $"{{ \"{BundleSettings.QuestionWordMember}\": \"  Look\\nhere  \" }}");
        Assert.Equal("Look here", BundleSettings.ReadQuestionWord(written));
        var longer = temp.File(Path.Combine("long", "bundle.json"), $"{{ \"{BundleSettings.QuestionWordMember}\": \"" + new string('a', QuestionOpening.MaxWordLength + 20) + "\" }");
        Assert.Equal(QuestionOpening.MaxWordLength, BundleSettings.ReadQuestionWord(longer).Length);

        // A word that did not read stays in the file through a change of another switch (AX-5.3).
        var number = temp.File(Path.Combine("number", "bundle.json"), $"{{ \"{BundleSettings.QuestionWordMember}\": 12 }}");
        Assert.True(BundleSettings.Change(number, () => [], settings => settings.KeepEventLog = true));
        Assert.Equal("12", System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(number))![BundleSettings.QuestionWordMember]!.ToJsonString());
    }

    /// <summary>
    /// A file of before the default became "Attention" (the maintainer, 2026-12-20: "change the default pre-string for
    /// these dialogs to be attention"): its word stood under the former member, and every change of the file wrote the
    /// default "Action" there whether or not the user typed it. That default gives the new one; any other text there
    /// is the user's own and stays, until the user saves a word, which the new member holds from then on.
    /// </summary>
    [Fact]
    public void A_file_of_before_says_attention_for_the_former_default_and_keeps_a_word_of_the_users()
    {
        using var temp = new TempFolder("bundle-settings-tests");
        var former = BundleSettings.FormerQuestionWordMember;
        var old = temp.File(Path.Combine("old", "bundle.json"), $"{{ \"checkForUpdates\": true, \"keepEventLog\": false, \"{former}\": \"{QuestionOpening.FormerDefaultWord}\" }}");
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(old));
        // Another switch changed writes the new member empty of a word (null), and the default still stands.
        Assert.True(BundleSettings.Change(old, () => [], settings => settings.KeepEventLog = true));
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(old));

        var own = temp.File(Path.Combine("own", "bundle.json"), $"{{ \"{former}\": \"Look\" }}");
        Assert.Equal("Look", BundleSettings.ReadQuestionWord(own));
        Assert.True(BundleSettings.Change(own, () => [], settings => settings.KeepEventLog = true));
        Assert.Equal("Look", BundleSettings.ReadQuestionWord(own));
        // The user's empty word of before stays empty: the kind alone.
        Assert.Equal(string.Empty, BundleSettings.ReadQuestionWord(temp.File(Path.Combine("empty", "bundle.json"), $"{{ \"{former}\": \"\" }}")));

        // A word saved now is the new member's, the former one left as it was and no longer read: the former
        // default typed by the user is his own from then on.
        Assert.True(BundleSettings.Change(old, () => [], settings => settings.QuestionWord = QuestionOpening.FormerDefaultWord));
        Assert.Equal(QuestionOpening.FormerDefaultWord, BundleSettings.ReadQuestionWord(old));
        Assert.True(BundleSettings.Change(own, () => [], settings => settings.QuestionWord = string.Empty));
        Assert.Equal(string.Empty, BundleSettings.ReadQuestionWord(own));
        Assert.Equal("\"Look\"", System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(own))![former]!.ToJsonString());
    }

    /// <summary>
    /// Keep recent files and folders (docs/axKit/SPEC.md AX-5.12): never set, it is what the lists already kept say, which
    /// is asked only then; set, on or off, it is what the file says, whatever the lists hold.
    /// </summary>
    [Fact]
    public void The_recent_lists_switch_never_set_follows_the_lists_kept_and_set_is_the_files()
    {
        using var temp = new TempFolder("bundle-settings-tests");
        var missing = Path.Combine(temp.Path, "missing", "bundle.json");
        Assert.False(BundleSettings.KeepsRecentLists(missing, () => false));
        Assert.True(BundleSettings.KeepsRecentLists(missing, () => true));
        var never = temp.File(Path.Combine("never", "bundle.json"), $"{{ \"{BundleSettings.KeepRecentListsMember}\": null, \"keepEventLog\": true }}");
        Assert.True(BundleSettings.KeepsRecentLists(never, () => true));
        var damaged = temp.File(Path.Combine("damaged", "bundle.json"), $"{{ \"{BundleSettings.KeepRecentListsMember}\": \"maybe\" }}");
        Assert.False(BundleSettings.KeepsRecentLists(damaged, () => false));

        var on = temp.File(Path.Combine("on", "bundle.json"), $"{{ \"{BundleSettings.KeepRecentListsMember}\": true }}");
        var off = temp.File(Path.Combine("off", "bundle.json"), $"{{ \"{BundleSettings.KeepRecentListsMember}\": false }}");
        Assert.True(BundleSettings.KeepsRecentLists(on, () => throw new InvalidOperationException("asked while set")));
        Assert.False(BundleSettings.KeepsRecentLists(off, () => throw new InvalidOperationException("asked while set")));
    }

    /// <summary>An install keeps a list already when an app's own file or Recently closed holds an entry; a fresh one, with no file or empty lists, keeps none.</summary>
    [Fact]
    public void An_install_that_keeps_a_list_is_told_from_the_apps_files_and_recently_closed()
    {
        using var temp = new TempFolder("bundle-settings-tests");
        var closed = Path.Combine(temp.Path, "recently-closed.json");
        Assert.False(BundleSettings.ListsKeptAlready(() => [], closed));
        Assert.False(BundleSettings.ListsKeptAlready(() => [null, "{ \"recentFiles\": [] }", "{ \"favorites\": [\"C:\\\\music\"] }", "not json"], closed));
        Assert.True(BundleSettings.ListsKeptAlready(() => [null, "{ \"recentFolders\": [\"C:\\\\work\"] }"], closed));
        Assert.True(RecentlyClosed.Remember(closed, "axDown", @"C:\work\a.md"));
        Assert.True(BundleSettings.ListsKeptAlready(() => [], closed));
    }

    /// <summary>
    /// The second reader of 2026-12-25 (Low): the switch is saved the first time it is decided, so that a cleared list never
    /// turns it off. Settled where never set, it holds what it read; once set, settling writes nothing and changes nothing.
    /// </summary>
    [Fact]
    public void Settled_the_switch_stays_what_it_read_once_the_lists_are_empty()
    {
        using var temp = new TempFolder("bundle-settings-tests");
        var path = Path.Combine(temp.Path, "bundle.json");
        var keptAlready = true;
        Assert.True(BundleSettings.KeepsRecentLists(path, () => keptAlready));
        Assert.True(BundleSettings.SettleRecentLists(path, () => [], () => keptAlready));
        // The lists cleared: the switch read from the file stays on.
        keptAlready = false;
        Assert.True(BundleSettings.KeepsRecentLists(path, () => keptAlready));

        var text = File.ReadAllText(path);
        Assert.True(BundleSettings.SettleRecentLists(path, () => [], () => throw new InvalidOperationException("asked while set")));
        Assert.Equal(text, File.ReadAllText(path));

        // A fresh install settled is off, and the user's own on is kept by a later settling.
        var fresh = Path.Combine(temp.Path, "fresh", "bundle.json");
        Assert.True(BundleSettings.SettleRecentLists(fresh, () => [], () => false));
        Assert.False(BundleSettings.KeepsRecentLists(fresh, () => true));
        Assert.True(BundleSettings.Change(fresh, () => [], settings => settings.KeepRecentLists = true));
        Assert.True(BundleSettings.SettleRecentLists(fresh, () => [], () => false));
        Assert.True(BundleSettings.KeepsRecentLists(fresh, () => false));
    }
}
