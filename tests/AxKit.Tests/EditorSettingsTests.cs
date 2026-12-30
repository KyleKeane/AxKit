using AxKit.Core;

namespace AxKit.Tests;

/// <summary>axDown's settings file (docs/axDown/SPEC.md AD-8): round trip, defaults, sanity checks.</summary>
public sealed class EditorSettingsTests
{
    [Fact]
    public void Settings_round_trip_through_the_file()
    {
        var path = Path.Combine(Path.GetTempPath(), "axdown-tests", Guid.NewGuid().ToString("N"), "axDown.json");
        try
        {
            var settings = new EditorSettings { FontFamily = "Consolas", FontSize = 14, FontBold = true };
            settings.Window = new WindowPlacement { X = 10, Y = 20, Width = 800, Height = 600, Maximized = true };
            settings.RememberFile(@"C:\work\a.md");
            SettingsText.Write(path, settings);

            var loaded = EditorSettings.Load(path, out var error);
            Assert.Null(error);
            Assert.Equal("Consolas", loaded.FontFamily);
            Assert.Equal(14, loaded.FontSize);
            Assert.True(loaded.FontBold);
            Assert.True(loaded.Window!.Maximized);
            Assert.Equal([@"C:\work\a.md"], loaded.RecentFiles);
            // Word wrap left the file for the theme's display settings (TH-6); a key from an earlier version is ignored.
            Assert.DoesNotContain("wordWrap", File.ReadAllText(path));
            File.WriteAllText(path, "{ \"wordWrap\": false, \"fontSize\": 12 }");
            Assert.Equal(12, EditorSettings.Load(path, out error).FontSize);
            Assert.Null(error);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    [Fact]
    public void Missing_file_gives_the_defaults()
    {
        var settings = EditorSettings.Load(Path.Combine(Path.GetTempPath(), "axdown-tests", Guid.NewGuid().ToString("N"), "axDown.json"), out var error);
        Assert.Null(error);
        Assert.Null(settings.FontFamily);
        Assert.Equal(0, settings.FontSize);
        Assert.Null(settings.Window);
    }

    [Fact]
    public void Odd_values_are_put_right_after_loading()
    {
        using var temp = new TempFolder("axdown-tests");
        var path = Path.Combine(temp.Path, "axDown.json");
        File.WriteAllText(path, "{ \"fontFamily\": \"  \", \"fontSize\": 500, \"window\": { \"width\": 10, \"height\": 10 }, \"recentFiles\": [\" \", \"C:\\\\work\\\\a.md\"] }");
        var settings = EditorSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Null(settings.FontFamily);
        Assert.Equal(0, settings.FontSize);
        Assert.Null(settings.Window);
        Assert.Equal([@"C:\work\a.md"], settings.RecentFiles);
    }

    /// <summary>Options, Text, Say line numbers (docs/axDown/SPEC.md AD-2.9, AD-8): off at first, and kept in the file once on.</summary>
    [Fact]
    public void Say_line_numbers_is_off_at_first_and_kept_once_on()
    {
        using var temp = new TempFolder("axdown-tests");
        var path = Path.Combine(temp.Path, "axDown.json");
        Assert.False(EditorSettings.Load(path, out _).SayLineNumbers);
        Assert.False(new EditorSettings().SayLineNumbers);

        SettingsText.Write(path, new EditorSettings { SayLineNumbers = true });
        Assert.True((bool)System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!["sayLineNumbers"]!);
        Assert.True(EditorSettings.Load(path, out var error).SayLineNumbers);
        Assert.Null(error);

        Assert.True(new EditorSettings().Change(path, settings => ((EditorSettings)settings).SayLineNumbers = false));
        Assert.False(EditorSettings.Load(path, out _).SayLineNumbers);
    }

    /// <summary>File → Open recent file (docs/axDown/SPEC.md AD-4.1): a file opened goes into the recent files; the newest first, once each and ten at most are <see cref="RecentPathsTests"/>'.</summary>
    [Fact]
    public void A_remembered_file_goes_into_the_recent_files()
    {
        var settings = new EditorSettings();
        settings.RememberFile(@"C:\work\a.md");
        settings.RememberFile(@"C:\work\b.md");
        Assert.Equal([@"C:\work\b.md", @"C:\work\a.md"], settings.RecentFiles);
    }

    /// <summary>
    /// The bundle's Keep recent files and folders (docs/axKit/SPEC.md AX-5.12): off, a file opened leaves the recent files
    /// as they are; on, it goes to their front. The file's member is one the clear empties (<see cref="RecentPaths.ListMembers"/>).
    /// </summary>
    [Fact]
    public void A_file_opened_while_the_recent_lists_are_off_is_not_kept()
    {
        var settings = new EditorSettings { RecentFiles = [@"C:\work\a.md"] };
        settings.RememberFile(@"C:\work\b.md", kept: false);
        Assert.Equal([@"C:\work\a.md"], settings.RecentFiles);
        settings.RememberFile(@"C:\work\b.md", kept: true);
        Assert.Equal([@"C:\work\b.md", @"C:\work\a.md"], settings.RecentFiles);

        Assert.Equal(2, RecentPaths.CountIn(System.Text.Json.JsonSerializer.Serialize(settings, SettingsFile.JsonOptions)));
    }
}
