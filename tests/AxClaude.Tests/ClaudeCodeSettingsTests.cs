using AxClaude.Core;
using AxClaude.Core.Transcript;

namespace AxClaude.Tests;

/// <summary>Claude Code's settings as axClaude offers them (SPEC.md FR-14): the table and the user settings file's path.</summary>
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
            Assert.Equal(CommandInteraction.Picker, SlashCommands.Find(setting.Target)?.Interaction);
        }
    }

    [Fact]
    public void Nothing_from_the_risks_is_offered()
    {
        // What turns screen reader mode off, changes how Claude Code draws, takes the keys of the input, or skips the
        // permission checks (docs/axClaude/SPEC.md FR-14.4).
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
