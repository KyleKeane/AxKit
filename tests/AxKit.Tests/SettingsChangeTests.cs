using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// A window's change of its settings (docs/axKit/SPEC.md AX-5.7): the window base's <c>ChangeSettings</c> makes one
/// change on the window's own settings and through <see cref="WindowSettings.Change"/> on the file as it is, so the
/// file gains exactly what the change touched. One test for each kind of change a window makes, on the editors'
/// settings; and the rule that nothing writes a settings object whole.
/// </summary>
public sealed class SettingsChangeTests
{
    /// <summary>The file as another window left it: its recent files and a font of its own.</summary>
    private static string AnotherWindowsFile(TempFolder temp) =>
        temp.File("axDown.json", """{ "fontFamily": "Theirs", "fontSize": 20, "recentFiles": ["C:\\theirs.md"], "newer": 1 }""");

    [Fact]
    public void A_change_of_several_members_writes_exactly_those()
    {
        using var temp = new TempFolder("axkit-settings-change");
        var path = AnotherWindowsFile(temp);
        var mine = new EditorSettings { RecentFiles = [@"C:\mine.md"], Window = new WindowPlacement { X = 1, Y = 2, Width = 800, Height = 600 } };
        Assert.True(mine.Change(path, settings =>
        {
            settings.FontFamily = "Mine";
            settings.FontBold = true;
        }));

        var file = EditorSettings.Load(path, out _);
        Assert.Equal("Mine", file.FontFamily);
        Assert.True(file.FontBold);
        // Not touched by this change: the other window's size and list stay, and this window's own place is not written.
        Assert.Equal(20, file.FontSize);
        Assert.Equal([@"C:\theirs.md"], file.RecentFiles);
        Assert.Null(file.Window);
        Assert.Contains("\"newer\": 1", File.ReadAllText(path));
    }

    [Fact]
    public void A_list_is_written_whole_from_the_windows_own()
    {
        // "A list both windows changed is mine whole": the window's list, a copy, replaces the file's.
        using var temp = new TempFolder("axkit-settings-change");
        var path = AnotherWindowsFile(temp);
        var mine = new EditorSettings { RecentFiles = [@"C:\old.md"] };
        mine.RememberFile(@"C:\new.md");
        Assert.True(mine.Change(path, settings => ((EditorSettings)settings).RecentFiles = [.. mine.RecentFiles]));

        var file = EditorSettings.Load(path, out _);
        Assert.Equal([@"C:\new.md", @"C:\old.md"], file.RecentFiles);
        Assert.Equal("Theirs", file.FontFamily);
    }

    [Fact]
    public void The_close_writes_the_windows_place_alone()
    {
        using var temp = new TempFolder("axkit-settings-change");
        var path = AnotherWindowsFile(temp);
        var mine = new EditorSettings { FontFamily = "Mine", RecentFiles = [@"C:\mine.md"] };
        var placement = new WindowPlacement { X = 10, Y = 20, Width = 900, Height = 700, Maximized = true };
        Assert.True(mine.Change(path, settings => settings.Window = placement));

        var file = EditorSettings.Load(path, out _);
        Assert.Equal(900, file.Window!.Width);
        Assert.True(file.Window.Maximized);
        Assert.Equal("Theirs", file.FontFamily);
        Assert.Equal([@"C:\theirs.md"], file.RecentFiles);

        // The window base's close is that change and no other write of the settings (read off the source, as no test makes a window).
        var form = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.cs"));
        var closing = form[form.IndexOf("protected override void OnFormClosing(", StringComparison.Ordinal)..];
        closing = closing[..closing.IndexOf("base.OnFormClosing(e);", StringComparison.Ordinal)];
        Assert.Contains("SaveWindow();", closing, StringComparison.Ordinal);
        Assert.DoesNotContain("ChangeSettings", closing, StringComparison.Ordinal);
        Assert.Contains("Settings.Change(SettingsPath, settings => settings.Window = placement);", form, StringComparison.Ordinal);
    }

    /// <summary>
    /// No settings object is written whole outside <see cref="SettingsFile.Change{T}"/>: the bundle's options for a
    /// settings file serialize nothing anywhere else, so a whole write would need them, and there is no Save.
    /// </summary>
    [Fact]
    public void Nothing_but_the_change_writes_a_settings_object()
    {
        var src = Path.Combine(SourceTexts.RepositoryRoot(), "src");
        var writers = Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(file => File.ReadAllText(file).Contains("SettingsFile.JsonOptions", StringComparison.Ordinal) || File.ReadAllText(file).Contains("SettingsFile.Save(", StringComparison.Ordinal))
            .Select(file => Path.GetRelativePath(src, file))
            .ToList();
        Assert.Empty(writers);
    }
}
