using AxKit.Core;
using AxStart.Core;

namespace AxStart.Tests;

/// <summary>axStart's settings around the hotkey (SPEC.md AS-5.1): the values kept, nonsense mended.</summary>
public sealed class StartSettingsTests
{
    [Fact]
    public void Settings_keep_their_values_and_mend_nonsense()
    {
        using var temp = new TempFolder("axstart-tests");
        var folder = temp.Path;
        var path = Path.Combine(folder, "axStart.json");
        var settings = StartSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal("Ctrl+Shift+Space", settings.HotkeyText);
        Assert.True(settings.StartWithWindows);
        Assert.True(settings.SayFirstMatch);

        Assert.True(settings.Change(path, changed => ((StartSettings)changed).HotkeyText = "Ctrl+Alt+K"));
        Assert.True(settings.Change(path, changed => ((StartSettings)changed).Started("Notepad")));
        Assert.True(settings.Change(path, changed => ((StartSettings)changed).Started("notepad")));
        var back = StartSettings.Load(path, out _);
        Assert.Equal(new Hotkey(Hotkey.Control | Hotkey.Alt, 0x4B), back.Key);
        Assert.Equal(2, back.Starts["NOTEPAD"]);

        File.WriteAllText(path, """{ "hotkey": "Shift+A", "starts": { "Notepad": 3, "": 4, "Calculator": -3 } }""");
        var mended = StartSettings.Load(path, out _);
        Assert.Equal("Ctrl+Shift+Space", mended.HotkeyText);
        Assert.Equal(3, mended.Starts["notepad"]);
        Assert.Single(mended.Starts);
    }

    /// <summary>
    /// Bundle AX-5.3: a file that names a program twice in <c>starts</c>, capitals aside, is a file that cannot be read,
    /// as any settings file that names a member twice: the two counts are not added and neither is taken, every setting
    /// is its default (the hotkey and the other keys among them), the error says so, and no change writes over the file.
    /// </summary>
    [Fact]
    public void A_file_that_names_a_program_twice_is_not_read_and_not_written()
    {
        using var temp = new TempFolder("axstart-tests");
        var path = temp.File("axStart.json", """{ "hotkey": "Ctrl+Alt+K", "startWithWindows": false, "starts": { "Notepad": 2, "notepad": 1 } }""");
        var bytes = File.ReadAllBytes(path);

        var settings = StartSettings.Load(path, out var error);

        Assert.True(SettingsFile.NotRead(error));
        Assert.Contains("it names \"notepad\" twice.", error, StringComparison.Ordinal);
        Assert.Equal("Ctrl+Shift+Space", settings.HotkeyText);
        Assert.True(settings.StartWithWindows);
        Assert.Empty(settings.Starts);
        Assert.False(settings.Change(path, changed => ((StartSettings)changed).Started("Calculator")));
        Assert.Equal(bytes, File.ReadAllBytes(path));
    }

    /// <summary>
    /// AS-4.4 (the maintainer's keys of 2026-12-20): Add a task on Ctrl+Shift+Period and Run an automation on
    /// Ctrl+Shift+Slash at first, also for a file written before they were; a key the user gave to nothing stays off, a
    /// chosen key stays, and one that cannot be a key is the default.
    /// </summary>
    [Fact]
    public void The_two_keys_of_soon_are_period_and_slash_at_first_and_a_choice_stays()
    {
        using var temp = new TempFolder("axstart-tests");
        var path = Path.Combine(temp.Path, "axStart.json");
        var settings = StartSettings.Load(path, out _);
        Assert.Equal("Ctrl+Shift+Period", settings.AddTaskKey!.ToString());
        Assert.Equal("Ctrl+Shift+Slash", settings.AutomationKey!.ToString());

        File.WriteAllText(path, """{ "hotkey": "Ctrl+Shift+Space" }""");
        var older = StartSettings.Load(path, out _);
        Assert.Equal("Ctrl+Shift+Period", older.AddTaskHotkeyText);
        Assert.Equal("Ctrl+Shift+Slash", older.AutomationHotkeyText);

        File.WriteAllText(path, """{ "addTaskHotkey": "", "automationHotkey": "Ctrl+Alt+Shift+F4" }""");
        var chosen = StartSettings.Load(path, out _);
        Assert.Null(chosen.AddTaskKey);
        Assert.Equal(string.Empty, chosen.AddTaskHotkeyText);
        Assert.Equal("Ctrl+Alt+Shift+F4", chosen.AutomationHotkeyText);

        File.WriteAllText(path, """{ "addTaskHotkey": "shift+a" }""");
        Assert.Equal("Ctrl+Shift+Period", StartSettings.Load(path, out _).AddTaskHotkeyText);
    }
}
