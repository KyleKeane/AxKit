using AxKit.Core;
using AxTemplate.Core;

namespace AxTemplate.Tests;

/// <summary>
/// <see cref="TemplateSettings"/> (docs/axTemplate/SPEC.md TP-1.3, TP-7.2): the one settings file of both windows, its
/// defaults, the clipboard's wait, and the three keys that start from the text, a file of before 2026-12-20 included.
/// </summary>
public sealed class TemplateSettingsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "axTemplate-tests-" + TempFolder.Run + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    // ---- the file (TP-7.2) ----

    [Fact]
    public void A_missing_settings_file_gives_the_defaults()
    {
        var settings = TemplateSettings.Load(Path.Combine(_folder, "axTemplate.json"), out var error);
        Assert.Null(error);
        Assert.Equal("Ctrl+Shift+Right bracket", settings.HotkeyText);
        Assert.Empty(settings.RecentTemplates);
        Assert.Equal(600, settings.GiveBackMs);
    }

    /// <summary>TP-4.3, TP-D6: the wait before the clipboard comes back is one of the menu's choices; another number is the default again.</summary>
    [Fact]
    public void The_clipboard_wait_is_one_of_its_choices()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "axTemplate.json");
        File.WriteAllText(path, """{ "giveBackMs": 2000 }""");
        Assert.Equal(2000, TemplateSettings.Load(path, out _).GiveBackMs);
        File.WriteAllText(path, """{ "giveBackMs": 5 }""");
        Assert.Equal(600, TemplateSettings.Load(path, out _).GiveBackMs);
        Assert.Equal(["0.3 seconds", "0.6 seconds", "1 second", "2 seconds", "4 seconds"], TemplateSettings.GiveBackChoices.Select(TemplateSettings.SaidWait));
    }

    // ---- the three keys (TP-1.3) ----

    /// <summary>
    /// TP-1.3, TP-D11: the launcher's former defaults, Apostrophe and Semicolon (axHelp's two keys since 2026-12-20), are
    /// taken over to Right bracket, so that axTemplate never asks for axHelp's keys whichever starts first; a chosen key
    /// is kept.
    /// </summary>
    [Theory]
    [InlineData("Ctrl+Shift+Apostrophe")]
    [InlineData("Ctrl+Shift+Semicolon")]
    public void The_former_defaults_now_axHelps_are_taken_over_and_a_chosen_key_is_kept(string former)
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "axTemplate.json");
        File.WriteAllText(path, "{ \"hotkey\": \"" + former + "\" }");
        Assert.Equal("Ctrl+Shift+Right bracket", TemplateSettings.Load(path, out _).HotkeyText);
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Alt+Shift+T" }""");
        Assert.Equal("Ctrl+Alt+Shift+T", TemplateSettings.Load(path, out _).HotkeyText);
    }

    [Fact]
    public void The_three_keys_are_next_to_each_other_at_first()
    {
        var settings = new TemplateSettings();
        Assert.Equal("Ctrl+Shift+Right bracket", settings.Key.ToString());
        Assert.Equal("Ctrl+Shift+Left bracket", settings.ReplaceKey!.ToString());
        Assert.Equal("Ctrl+Shift+Backslash", settings.NewTemplateKey!.ToString());
    }

    [Fact]
    public void A_key_given_to_nothing_stays_off_and_a_key_that_cannot_be_one_is_the_default()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "axTemplate.json");
        File.WriteAllText(path, """{ "replaceAtOnceHotkey": "shift+a", "newTemplateHotkey": "" }""");
        var settings = TemplateSettings.Load(path, out _);
        Assert.Equal("Ctrl+Shift+Left bracket", settings.ReplaceHotkeyText);
        Assert.Null(settings.NewTemplateKey);
        Assert.Equal(string.Empty, settings.NewTemplateHotkeyText);
        // A file without them has the defaults.
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Alt+Shift+F7" }""");
        settings = TemplateSettings.Load(path, out _);
        Assert.Equal("Ctrl+Shift+Left bracket", settings.ReplaceHotkeyText);
        Assert.Equal("Ctrl+Shift+Backslash", settings.NewTemplateHotkeyText);
    }

    /// <summary>
    /// TP-1.3, TP-D11 (the maintainer's keys of 2026-12-20): a file of before that day, every key at its default then,
    /// reads as the keys of now: the launcher on Right bracket, New template moved from Right bracket to Backslash so that
    /// the two never ask for one key, and Search with the text's member dropped and never written back.
    /// </summary>
    [Fact]
    public void A_file_of_the_keys_until_2026_12_20_reads_as_the_keys_of_now()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "axTemplate.json");
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Shift+Semicolon", "searchWithTextHotkey": "Ctrl+Shift+Apostrophe", "replaceAtOnceHotkey": "Ctrl+Shift+Left bracket", "newTemplateHotkey": "Ctrl+Shift+Right bracket", "giveBackMs": 1000 }""");
        var settings = TemplateSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal("Ctrl+Shift+Right bracket", settings.HotkeyText);
        Assert.Equal("Ctrl+Shift+Left bracket", settings.ReplaceHotkeyText);
        Assert.Equal("Ctrl+Shift+Backslash", settings.NewTemplateHotkeyText);
        Assert.Equal(1000, settings.GiveBackMs);

        Assert.True(settings.Change(path, _ => { }));
        var written = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        Assert.False(written.ContainsKey(TemplateSettings.RetiredSearchWithTextMember));
        Assert.Equal("Ctrl+Shift+Right bracket", (string?)written["hotkey"]);
        Assert.Equal("Ctrl+Shift+Backslash", (string?)written["newTemplateHotkey"]);
    }

    /// <summary>TP-1.3: a key the user chose stays where it is, New template's included, and one turned off stays off.</summary>
    [Fact]
    public void Chosen_keys_stay_where_they_are()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "axTemplate.json");
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Alt+Shift+F7", "searchWithTextHotkey": "", "replaceAtOnceHotkey": "", "newTemplateHotkey": "Ctrl+Alt+Shift+F3" }""");
        var settings = TemplateSettings.Load(path, out _);
        Assert.Equal("Ctrl+Alt+Shift+F7", settings.HotkeyText);
        Assert.Null(settings.ReplaceKey);
        Assert.Equal("Ctrl+Alt+Shift+F3", settings.NewTemplateHotkeyText);
    }

    [Fact]
    public void A_change_of_one_key_changes_that_key_alone()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "axTemplate.json");
        File.WriteAllText(path, """{ "hotkey": "Ctrl+Alt+Shift+F7", "newTemplateHotkey": "Ctrl+Alt+Shift+F5" }""");
        var settings = TemplateSettings.Load(path, out _);
        Assert.True(settings.Change(path, changed => ((TemplateSettings)changed).ReplaceHotkeyText = string.Empty));
        var written = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        Assert.Equal(string.Empty, (string?)written["replaceAtOnceHotkey"]);
        Assert.Equal("Ctrl+Alt+Shift+F7", (string?)written["hotkey"]);
        Assert.Equal("Ctrl+Alt+Shift+F5", (string?)written["newTemplateHotkey"]);
        var read = TemplateSettings.Load(path, out _);
        Assert.Null(read.ReplaceKey);
        Assert.Equal("Ctrl+Alt+Shift+F5", read.NewTemplateHotkeyText);
    }

    [Theory]
    [InlineData("Ctrl+Shift+Left bracket")]
    [InlineData("Ctrl+Shift+Right bracket")]
    [InlineData("Ctrl+Shift+Backslash")]
    [InlineData("ctrl+shift+left bracket")]
    public void The_bracket_keys_read_as_hotkeys(string text)
    {
        var key = Hotkey.Parse(text);
        Assert.NotNull(key);
        Assert.Null(key!.Refusal());
        Assert.Equal(text, key.ToString(), ignoreCase: true);
    }
}
