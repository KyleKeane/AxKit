namespace AxChatCloud.Core;

/// <summary>
/// A setting of Claude Code's that axChatCloud offers (SPEC.md FR-14): its id; its menu text, mnemonic marked; the slash
/// command that reaches it, which the window asks a value for in its own list (stream-mode.md SM-5.5); and Claude
/// Code's default in words.
/// </summary>
public sealed record ClaudeCodeSetting(string Id, string Name, string Target, string Default);

/// <summary>
/// The one place of Claude Code's settings in axChatCloud (root CLAUDE.md rule 12, beside <c>ClaudeCodeTexts</c>;
/// SPEC.md FR-14): the table of the settings the menus offer, and where Claude Code's user settings file is. Checked
/// against Claude Code's documentation (code.claude.com/docs/en/settings, env-vars, commands) and the installed Claude
/// Code of <see cref="CheckedWith"/>; checked again when <c>tools/upstream.ps1</c> reports a new version.
/// Never offered: anything that turns off how axChatCloud reads Claude Code, vim mode, and the modes that skip
/// permission checks.
/// </summary>
public static class ClaudeCodeSettings
{
    /// <summary>The Claude Code version the table was checked against (<c>claude --version</c>, 2026-11-15).</summary>
    public const string CheckedWith = "2.1.325";

    /// <summary>The variable that moves Claude Code's configuration folder (env-vars: "default: ~/.claude").</summary>
    public const string ConfigDirVariable = AxKit.Core.ClaudeCodeProgram.ConfigDirVariable;

    /// <summary>
    /// Slash commands: the window's own list asks for the value, the choice sent as the command with it. /model saves
    /// the choice as the default of new sessions; /effort's max is for the session only (docs: commands, model-config).
    /// </summary>
    public static readonly IReadOnlyList<ClaudeCodeSetting> All =
    [
        new("model", "Choose the m&odel...", "/model", "the default model of the account"),
        new("effort", "Choose the e&ffort...", "/effort", "the model's own effort level"),
    ];

    /// <summary>The setting of that id; the table's ids are fixed, so an unknown one is a mistake in the code.</summary>
    public static ClaudeCodeSetting Find(string id) => All.First(setting => setting.Id == id);

    /// <summary>
    /// Claude Code's user settings file for a Claude Code started with <paramref name="childEnvironment"/> (the
    /// environment axChatCloud gives it): <c>settings.json</c> in its <see cref="ConfigDirVariable"/> folder when that is
    /// set to a full path, else in <c>.claude</c> under <paramref name="home"/> (settings: "On Windows, ~/.claude means
    /// %USERPROFILE%\.claude"). Never a project's files.
    /// </summary>
    public static string UserSettingsFile(string home, IReadOnlyDictionary<string, string> childEnvironment) =>
        childEnvironment.TryGetValue(ConfigDirVariable, out var folder) && Path.IsPathFullyQualified(folder.Trim())
            ? Path.Combine(folder.Trim(), "settings.json")
            : Path.Combine(home, ".claude", "settings.json");
}
