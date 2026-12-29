using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The recent-path lists every settings class keeps (docs/axKit/SPEC.md AX-9.5): the newest first, once each, ten at most, cleaned after loading.</summary>
[Trait("Holds", "user-privacy")]
public sealed class RecentPathsTests
{
    [Fact]
    public void Remember_puts_the_newest_first_once_whatever_its_case_and_keeps_ten()
    {
        var paths = new List<string>();
        for (var i = 0; i < 12; i++)
        {
            RecentPaths.Remember(paths, $@"C:\work\{i}.md");
        }

        RecentPaths.Remember(paths, @"c:\WORK\11.md");
        RecentPaths.Remember(paths, @"C:\work\3.md");
        Assert.Equal(RecentPaths.Max, paths.Count);
        Assert.Equal([@"C:\work\3.md", @"c:\WORK\11.md", @"C:\work\10.md"], paths.Take(3));
        Assert.DoesNotContain(@"C:\work\0.md", paths);
    }

    [Fact]
    public void A_smaller_cap_holds()
    {
        var paths = new List<string>();
        for (var i = 0; i < 5; i++)
        {
            RecentPaths.Remember(paths, $@"C:\work\{i}", max: 3);
        }

        Assert.Equal([@"C:\work\4", @"C:\work\3", @"C:\work\2"], paths);
    }

    [Fact]
    public void The_recent_lists_are_off_at_first_and_an_existing_user_s_stay_kept()
    {
        // AX-5.12 (2026-12-25): the switch as set wins; never set, a fresh install keeps none and one that keeps a list keeps it.
        Assert.False(RecentPaths.Kept(null, keptAlready: false));
        Assert.True(RecentPaths.Kept(null, keptAlready: true));
        Assert.False(RecentPaths.Kept(false, keptAlready: true));
        Assert.True(RecentPaths.Kept(true, keptAlready: false));

        // A list that is not kept is neither added to nor emptied.
        var paths = new List<string> { @"C:\work\a.md" };
        RecentPaths.Remember(paths, @"C:\work\b.md", kept: false);
        Assert.Equal([@"C:\work\a.md"], paths);
        RecentPaths.Remember(paths, @"C:\work\b.md", kept: true);
        Assert.Equal([@"C:\work\b.md", @"C:\work\a.md"], paths);
    }

    /// <summary>
    /// Every remembering of a recent list in a window (AX-5.12) passes the bundle's switch itself: a call of a settings
    /// class's Remember either gives it as its second argument, or stands under a read of the switch a few lines above
    /// (<c>BundleSettings.KeepsRecentLists()</c>); a plain Remember adds whatever the switch says, so a window that calls
    /// one without the read would keep what the user turned off. The code alone is read, comments left out.
    /// </summary>
    [Fact]
    public void Every_window_s_remembering_of_a_recent_list_reads_the_switch()
    {
        var root = SourceTexts.RepositoryRoot();
        var call = new System.Text.RegularExpressions.Regex(@"\.(RememberFile|RememberFolder|RememberRecentFolder|Remember)\((?<arguments>[^()]*)\)");
        var unread = new List<string>();
        var seen = 0;
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src"), "*Form*.cs", SearchOption.AllDirectories))
        {
            var name = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (name.Contains("/bin/", StringComparison.Ordinal) || name.Contains("/obj/", StringComparison.Ordinal))
            {
                continue;
            }

            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (System.Text.RegularExpressions.Match match in call.Matches(lines[i]))
                {
                    var arguments = match.Groups["arguments"].Value;
                    if (arguments.Length == 0 || arguments.Contains(',', StringComparison.Ordinal))
                    {
                        // Nothing to remember, or the switch given (RecentlyClosed.Remember takes its own read).
                        continue;
                    }

                    seen++;
                    var above = string.Join("\n", lines[Math.Max(0, i - 12)..i]);
                    if (!above.Contains("BundleSettings.KeepsRecentLists()", StringComparison.Ordinal))
                    {
                        unread.Add($"{name}:{i + 1}: {lines[i].Trim()}");
                    }
                }
            }
        }

        Assert.True(seen >= 5, "the windows' rememberings of a recent list were not found: the check reads nothing");
        Assert.True(unread.Count == 0, "A window remembers a recent list without the bundle's switch (AX-5.12): read BundleSettings.KeepsRecentLists() and pass it, or make no change while it is off: " + string.Join("; ", unread));
    }

    /// <summary>The console windows' recent folders (axChatCloud, axTerminal) follow the switch as every list does.</summary>
    [Fact]
    public void A_console_window_s_recent_folder_follows_the_switch()
    {
        var settings = new ConsoleStandIn { RecentFolders = [@"C:\one"] };
        settings.RememberRecentFolder(@"C:\two", kept: false);
        Assert.Equal([@"C:\one"], settings.RecentFolders);
        settings.RememberRecentFolder(@"C:\two", kept: true);
        Assert.Equal([@"C:\two", @"C:\one"], settings.RecentFolders);
        Assert.Equal(2, RecentPaths.CountIn(System.Text.Json.JsonSerializer.Serialize(settings, SettingsFile.JsonOptions)));
    }

    /// <summary>The console windows' settings without an app of their own: the shared class alone.</summary>
    private sealed class ConsoleStandIn : ConsoleSettings
    {
        public override bool Change(string path, Action<WindowSettings> change) => false;
    }

    [Fact]
    public void The_entries_of_a_file_s_recent_lists_are_counted()
    {
        Assert.Equal(0, RecentPaths.CountIn(null));
        Assert.Equal(0, RecentPaths.CountIn("not json"));
        Assert.Equal(0, RecentPaths.CountIn("[1, 2]"));
        Assert.Equal(0, RecentPaths.CountIn("{ \"recentFiles\": \"C:\\\\a.md\", \"favorites\": [\"C:\\\\b\"] }"));
        Assert.Equal(4, RecentPaths.CountIn("{ \"RecentFiles\": [\"C:\\\\a.md\"], \"recentFolders\": [\"C:\\\\a\", \"C:\\\\b\"], \"recent\": [\"C:\\\\m.mp3\"], \"recentTemplates\": [\"x\"], // a comment\n }"));
    }

    /// <summary>
    /// Clear recent files and folders (AX-5.12): every app's recent lists and Recently closed emptied, on stand-in files,
    /// the rest of each file as it was; a file without a list, and one that is not there, are not written.
    /// </summary>
    [Fact]
    public void The_clear_empties_every_list_and_keeps_the_rest_of_each_file()
    {
        using var temp = new TempFolder("recent-paths-tests");
        var down = temp.File("axDown.json", "{ \"fontSize\": 14, \"recentFiles\": [\"C:\\\\work\\\\a.md\", \"C:\\\\work\\\\b.md\"], \"unknown\": { \"kept\": true } }");
        var file = temp.File("axFile.json", "{ \"lastFolder\": \"C:\\\\work\", \"recentFolders\": [\"C:\\\\work\"], \"favorites\": [\"C:\\\\music\"] }");
        var calc = temp.File("axCalc.json", "{ \"keepHistory\": true }");
        var calcText = File.ReadAllText(calc);
        var missing = Path.Combine(temp.Path, "axMedia.json");
        var closed = Path.Combine(temp.Path, "recently-closed.json");
        Assert.True(RecentlyClosed.Remember(closed, "axDown", @"C:\work\a.md"));
        string[] apps = [down, file, calc, missing];

        Assert.Equal(4, RecentPaths.CountAll(apps, closed));
        Assert.Equal((4, true), RecentPaths.ClearAll(apps, closed));

        Assert.Equal(0, RecentPaths.CountAll(apps, closed));
        Assert.Empty(EditorSettings.Load(down, out _).RecentFiles);
        Assert.Equal(14, EditorSettings.Load(down, out _).FontSize);
        Assert.Contains("\"kept\": true", File.ReadAllText(down));
        Assert.Contains("C:\\\\music", File.ReadAllText(file));
        Assert.Contains("lastFolder", File.ReadAllText(file));
        Assert.Equal(calcText, File.ReadAllText(calc));
        Assert.False(File.Exists(missing));
        Assert.Empty(RecentlyClosed.Read(closed));
        Assert.Equal((0, true), RecentPaths.ClearAll(apps, closed));
    }

    /// <summary>The clear's words, each made once (AX-5.12).</summary>
    [Fact]
    public void The_clear_says_what_it_took_out()
    {
        Assert.Contains("12", RecentPaths.ClearedSaid(12), StringComparison.Ordinal);
        Assert.NotEqual(RecentPaths.ClearedSaid(1), RecentPaths.ClearedSaid(2).Replace('2', '1'));
        Assert.Contains("3", RecentPaths.ClearText(3, keptNow: true), StringComparison.Ordinal);
        Assert.NotEqual(RecentPaths.ClearText(3, keptNow: true), RecentPaths.ClearText(3, keptNow: false));
    }

    [Fact]
    public void Sanitize_cleans_what_the_file_held()
    {
        Assert.Empty(RecentPaths.Sanitize(null));
        var list = new List<string> { " ", @"C:\a", "", @"C:\b" };
        var cleaned = RecentPaths.Sanitize(list, max: 1);
        Assert.Same(list, cleaned);
        Assert.Equal([@"C:\a"], cleaned);
    }

    /// <summary>Text that is no whole path never stays in a list, so no entry can be read as an option.</summary>
    [Fact]
    public void Only_whole_paths_are_kept_so_no_entry_can_be_read_as_an_option()
    {
        var list = new List<string> { "--secret", @"C:\work\a.md", "/update", "notes.md", @"\work", @"C:relative", @"\\server\share\b.md", "-" };
        Assert.Equal([@"C:\work\a.md", @"\\server\share\b.md"], RecentPaths.Sanitize(list));
        Assert.False(RecentPaths.IsWhole(null));
        Assert.False(RecentPaths.IsWhole("--automation-home C:\\x"));
        Assert.True(RecentPaths.IsWhole(@"C:\"));
    }
}
