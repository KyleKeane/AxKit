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

    /// <summary>The word said before a question (<see cref="BundleSettings.QuestionWord"/>): "Action" until the user changes it, whatever is wrong with the file.</summary>
    [Fact]
    public void The_word_before_a_question_is_the_default_without_a_file_or_with_one_that_does_not_read()
    {
        using var temp = new TempFolder("bundle-settings-tests");
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(Path.Combine(temp.Path, "missing", "bundle.json")));
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(temp.File(Path.Combine("other", "bundle.json"), "{ \"keepEventLog\": true }")));
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(temp.File(Path.Combine("damaged", "bundle.json"), "{ not json")));
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(temp.File(Path.Combine("number", "bundle.json"), "{ \"questionWord\": 12 }")));
        Assert.Equal(QuestionOpening.DefaultWord, BundleSettings.ReadQuestionWord(temp.File(Path.Combine("null", "bundle.json"), "{ \"questionWord\": null }")));
        var held = temp.File(Path.Combine("held", "bundle.json"), "{ \"questionWord\": \"Look\" }");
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
        var written = temp.File(Path.Combine("written", "bundle.json"), "{ \"questionWord\": \"  Look\\nhere  \" }");
        Assert.Equal("Look here", BundleSettings.ReadQuestionWord(written));
        var longer = temp.File(Path.Combine("long", "bundle.json"), "{ \"questionWord\": \"" + new string('a', QuestionOpening.MaxWordLength + 20) + "\" }");
        Assert.Equal(QuestionOpening.MaxWordLength, BundleSettings.ReadQuestionWord(longer).Length);

        // A word that did not read stays in the file through a change of another switch (AX-5.3).
        var number = temp.File(Path.Combine("number", "bundle.json"), "{ \"questionWord\": 12 }");
        Assert.True(BundleSettings.Change(number, () => [], settings => settings.KeepEventLog = true));
        Assert.Equal("12", System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(number))!["questionWord"]!.ToJsonString());
    }
}
