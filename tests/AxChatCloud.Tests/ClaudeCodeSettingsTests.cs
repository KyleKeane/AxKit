using AxChatCloud.Core;
using AxChatCloud.Core.Transcript;

namespace AxChatCloud.Tests;

/// <summary>Claude Code's settings as axChatCloud offers them (SPEC.md FR-14): the table and the user settings file's path.</summary>
[Trait("Holds", "access-layer")]
public class ClaudeCodeSettingsTests
{
    [Fact]
    public void Every_setting_is_a_slash_command_with_its_default()
    {
        Assert.NotEmpty(ClaudeCodeSettings.All);
        Assert.Equal(ClaudeCodeSettings.All.Count, ClaudeCodeSettings.All.Select(setting => setting.Id).Distinct().Count());
        foreach (var setting in ClaudeCodeSettings.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(setting.Name), setting.Id);
            Assert.False(string.IsNullOrWhiteSpace(setting.Default), setting.Id);
            // A command the app knows, whose value the window's own list asks for (stream-mode.md SM-5.5).
            Assert.StartsWith("/", setting.Target);
            Assert.NotNull(SlashCommands.Find(setting.Target));
        }
    }

    /// <summary>
    /// Every setting of the table is placed in one menu of the window, each once (SPEC.md FR-14.3: Choose the model in
    /// Actions, Choose the effort in the Claude Code menu): the menus pick the settings by id, so a setting added to the
    /// table and to no menu would be offered nowhere. Read in the window's source, where the menus are made.
    /// </summary>
    [Fact]
    public void Every_setting_is_placed_in_one_menu()
    {
        var menus = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxChatCloud", "MainForm.Ui.cs"));
        var placed = System.Text.RegularExpressions.Regex.Matches(menus, @"AddClaudeCodeCommand\(\w+, ClaudeCodeSettings\.Find\(""(?<id>[^""]+)""\)\);")
            .Select(match => match.Groups["id"].Value)
            .Order(StringComparer.Ordinal);
        Assert.Equal(ClaudeCodeSettings.All.Select(setting => setting.Id).Order(StringComparer.Ordinal), placed);
    }

    [Fact]
    public void Nothing_from_the_risks_is_offered()
    {
        // What turns screen reader mode off, changes how Claude Code draws, takes the keys of the input, or skips the
        // permission checks (docs/axChatCloud/SPEC.md FR-14.4).
        string[] never =
        [
            "axScreenReader", "tui", "/tui", "viewMode", "/focus", "editorMode", "/vim", "statusLine", "/statusline",
            "maxProseWidth", "syntaxHighlightingDisabled", "prefersReducedMotion", "theme", "/theme", "permissions",
            "skipDangerousModePermissionPrompt", "env", "/config", "/permissions", "verbose", "showThinkingSummaries",
        ];
        foreach (var setting in ClaudeCodeSettings.All)
        {
            Assert.DoesNotContain(setting.Target, never);
        }
    }

    [Fact]
    public void The_user_settings_file_is_in_the_home_unless_Claude_Code_is_given_another_folder()
    {
        var none = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        Assert.Equal(Path.Combine(@"D:\home", ".claude", "settings.json"), ClaudeCodeSettings.UserSettingsFile(@"D:\home", none));

        var moved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["claude_config_dir"] = @"E:\claude-work" };
        Assert.Equal(Path.Combine(@"E:\claude-work", "settings.json"), ClaudeCodeSettings.UserSettingsFile(@"D:\home", moved));

        // A relative or empty folder is not one Claude Code could mean: the home's.
        var relative = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["CLAUDE_CONFIG_DIR"] = "~/.claude-work" };
        Assert.Equal(Path.Combine(@"D:\home", ".claude", "settings.json"), ClaudeCodeSettings.UserSettingsFile(@"D:\home", relative));
    }
}
