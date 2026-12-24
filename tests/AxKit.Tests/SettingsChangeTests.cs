using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// A window's change of its settings (docs/axKit/SPEC.md AX-5.7): the window base's <c>ChangeSettings</c> makes one
/// change on the window's own settings and through <see cref="WindowSettings.Change"/> on the file as it is, so the
/// file gains exactly what the change touched. One test for each kind of change a window makes, on the editors'
/// settings; the rule that nothing writes a settings object whole; and the rule that a refused change of settings never
/// changes the window's memory.
/// </summary>
[Trait("Holds", "user-data")]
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
        Assert.Contains("Settings.ChangeIfRead(SettingsPath, _settingsError, settings => settings.Window = placement);", form, StringComparison.Ordinal);
    }

    [Fact]
    public void A_window_whose_load_could_not_read_the_file_never_writes_its_lists_over_it()
    {
        // Another program holds the file as the window starts, so the window holds the defaults; the file is free again
        // at its first change, and that change must leave it as it was.
        using var temp = new TempFolder("axkit-settings-change");
        var path = AnotherWindowsFile(temp);
        var before = File.ReadAllBytes(path);
        EditorSettings mine;
        string? error;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            mine = EditorSettings.Load(path, out error);
        }

        Assert.True(SettingsFile.NotRead(error));
        Assert.Empty(mine.RecentFiles);
        mine.RememberFile(@"C:\new.md");
        Assert.False(mine.ChangeIfRead(path, error, settings => ((EditorSettings)settings).RecentFiles = [.. mine.RecentFiles]));
        Assert.False(mine.ChangeIfRead(path, error, settings => settings.Window = new WindowPlacement { X = 1, Y = 2, Width = 800, Height = 600 }));
        Assert.Equal(before, File.ReadAllBytes(path));
        Assert.False(File.Exists(path + ".bad"));

        // A load that read the file still writes, and so does one that lost a value alone (the file is in use).
        var read = EditorSettings.Load(path, out var none);
        Assert.Null(none);
        Assert.True(read.ChangeIfRead(path, none, settings => ((EditorSettings)settings).RecentFiles = [@"C:\new.md", @"C:\theirs.md"]));
        Assert.Equal([@"C:\new.md", @"C:\theirs.md"], EditorSettings.Load(path, out _).RecentFiles);
        Assert.False(SettingsFile.NotRead($"{path}: {SettingsFile.NotUnderstood}: fontSize."));
        Assert.True(read.ChangeIfRead(path, $"{path}: {SettingsFile.NotUnderstood}: fontSize.", settings => settings.FontBold = true));
        Assert.True(EditorSettings.Load(path, out _).FontBold);

        // The window base asks it for every change and for the close (read off the source, as no test makes a window).
        var form = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.cs"));
        Assert.Contains("Settings.ChangeIfRead(SettingsPath, _settingsError, settings => change((T)settings))", form, StringComparison.Ordinal);
    }

    /// <summary>
    /// No window writes its own settings file around <see cref="WindowSettings.ChangeIfRead"/> (AX-5.3): in every
    /// source of src, no change on the window's settings path, and in the window projects (every project but the pure
    /// <c>.Core</c> ones) no change of a window's settings object and no direct <see cref="SettingsFile.Change{T}"/>.
    /// The other files' own classes (<c>BundleSettings.Change</c>, <c>AiSettings.Change</c>) read the file fresh and
    /// are theirs.
    /// </summary>
    [Fact]
    public void No_window_changes_its_settings_file_but_through_ChangeIfRead()
    {
        var src = Path.Combine(SourceTexts.RepositoryRoot(), "src");
        var anywhere = new Regex(@"\.Change\(\s*SettingsPath\b");
        var inWindows = new Regex(@"(?<![A-Za-z])_?[sS]ettings\.Change\(|\bSettingsFile\.Change\b");
        var found = new List<string>();
        foreach (var file in Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)))
        {
            var project = Path.GetRelativePath(src, file).Split(Path.DirectorySeparatorChar)[0];
            var window = !project.EndsWith(".Core", StringComparison.Ordinal);
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                if (anywhere.IsMatch(lines[i]) || (window && inWindows.IsMatch(lines[i])))
                {
                    found.Add($"{Path.GetRelativePath(src, file)}: {lines[i].Trim()}");
                }
            }
        }

        Assert.Empty(found);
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

    /// <summary>An assignment into the window's settings object or a member of it, or a change of one of its lists.</summary>
    private static readonly Regex Change = new(
        @"\b(_settings|Settings)(\.\w+)+\s*(=(?![=>])|\+=|-=|\?\?=|\+\+|--)"
        + @"|\b(_settings|Settings)\.\w+\.(Add|AddRange|Insert|InsertRange|Remove|RemoveAll|RemoveAt|RemoveRange|Clear|Sort|Reverse)\("
        + @"|\b(_settings|Settings)\.(Remember|Add|Remove|Toggle|Forget|Set|Keep|Move|Clear|Change|Apply)\w*\(",
        RegexOptions.CultureInvariant);

    /// <summary>
    /// The lines that change a window's settings and are no change of the user's settings, each with why: the window's
    /// place, which passes every door (<c>ToolDoor.Exceptions</c>), and the change of the file itself inside
    /// ChangeSettings, after the door.
    /// </summary>
    private static readonly (string File, string Text, string Why)[] Judged =
    [
        ("src/AxKit.Forms/AxKitForm.cs", "Settings.ChangeIfRead(SettingsPath, _settingsError, settings => change((T)settings))", "ChangeSettings itself: the file's change after the door was asked"),
        ("src/AxKit.Forms/AxKitForm.cs", "Settings.ChangeIfRead(SettingsPath, _settingsError, settings => settings.Window = placement)", "the window's place, which passes every door (ToolDoor.Exceptions)"),
    ];

    /// <summary>
    /// A refused change of settings never changes the window's memory: every change of a window's settings goes through
    /// the action of <c>ChangeSettings</c>, <c>SettingsChanged</c> or <c>KeepRecent</c> (<c>AxKit.Forms/AxKitForm</c>),
    /// which the settings door asks before anything changes, never into the window's settings object before it. Read
    /// off the window sources (every <c>src/Ax*</c> project but the pure ones, and the shared window pieces): no
    /// assignment into the window's settings object (<c>_settings</c>, the base's <c>Settings</c>), no call that
    /// changes one of its lists, and no call of its own that changes it (Remember, Add, Remove, Toggle and the rest).
    /// An action's own parameter (<c>settings =&gt; settings.X = ...</c>) is what the change is made on, and passes.
    /// What it cannot see: a change made through an object the settings hold (<c>own.Name = </c> on a server taken from
    /// <c>_settings.Servers</c>; axMCP's rename makes a new object for that reason), a settings list handed to a helper
    /// that changes it (<c>Connections.Keep(_settings.Connections, ...)</c>; axChatLocal works on copies for that reason),
    /// and the settings under another name (a local that holds <c>_settings</c>). Those are held by review.
    /// </summary>
    [Fact]
    public void No_window_changes_its_settings_outside_a_change_of_settings()
    {
        var root = SourceTexts.RepositoryRoot();
        var found = new List<string>();
        foreach (var path in Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var file = Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/');
            var project = file.Split('/')[1];
            // The window sources: an app's window project and the shared window pieces; the pure projects hold the settings classes themselves.
            if (file.Contains("/bin/", StringComparison.Ordinal) || file.Contains("/obj/", StringComparison.Ordinal)
                || project.EndsWith(".Core", StringComparison.Ordinal) || project is "AxKit")
            {
                continue;
            }

            var lines = File.ReadAllLines(path);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.StartsWith("//", StringComparison.Ordinal) || line.StartsWith("///", StringComparison.Ordinal) || !Change.IsMatch(line))
                {
                    continue;
                }

                if (Judged.Any(entry => entry.File == file && line.Contains(entry.Text, StringComparison.Ordinal)))
                {
                    continue;
                }

                found.Add($"{file}:{i + 1} {line}");
            }
        }

        Assert.True(found.Count == 0,
            "A window's settings change inside the action of ChangeSettings, SettingsChanged or KeepRecent (AxKitForm), never before it: a refused change must leave the window as it was (the second look at c48220bd, M3). "
            + string.Join("; ", found));
    }

    [Fact]
    public void The_window_base_changes_nothing_before_the_door_and_says_nothing_for_a_refused_change()
    {
        var text = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Forms", "AxKitForm.cs")).ReplaceLineEndings("\n");
        string Member(string declaration)
        {
            var start = text.IndexOf(declaration, StringComparison.Ordinal);
            Assert.True(start >= 0, declaration);
            // Both members are a few lines: their text up to the next member's comment.
            var end = text.IndexOf("\n    /// <summary>", start, StringComparison.Ordinal);
            return text[start..(end < 0 ? text.Length : end)];
        }

        // A change that stands: false only when the door refused it, so that "Added" is never said beside a refusal.
        Assert.Contains("ChangeSettings(change) || !ToolDoor.SettingsClosed", Member("protected bool SettingsChanged<T>("), StringComparison.Ordinal);
        // A remembered path is left out quietly in a run through the tools, never refused aloud, and so is a place the
        // user's own hands did not name.
        Assert.Contains("protected void KeepRecent<T>(Action<T> change) where T : WindowSettings => KeepRecent(change, namedForTool: false);", text, StringComparison.Ordinal);
        var recent = Member("protected void KeepRecent<T>(Action<T> change, bool namedForTool)");
        Assert.InRange(recent.IndexOf("if (ToolDoor.KeepsRecent(namedForTool))", StringComparison.Ordinal), 0, recent.IndexOf("ChangeSettings(change);", StringComparison.Ordinal));
        // Recently closed under the same rule: the window's place left out quietly, by the place's own mark.
        var closed = Member("protected void KeepClosed(string path, bool namedForTool)");
        Assert.InRange(closed.IndexOf("if (ToolDoor.KeepsRecent(namedForTool))", StringComparison.Ordinal), 0, closed.IndexOf("RecentlyClosed.Remember(AppName, path);", StringComparison.Ordinal));
    }
}
