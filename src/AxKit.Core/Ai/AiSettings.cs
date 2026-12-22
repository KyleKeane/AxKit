using System.Text.Json.Serialization;

namespace AxKit.Core.Ai;

/// <summary>
/// AI help's one setting for the bundle (docs/axKit/ai-help.md AH-1.1), <c>%APPDATA%\AxKit\ai-help.json</c> through
/// <see cref="SettingsFile"/>: off by default; the folders Claude may read (AH-2.3); the model, empty for Claude Code's
/// default; and Claude Code's program when it is not where axKit looks (<see cref="ClaudeCodeProgram"/>), a relative
/// path taken from the settings folder (the automation's fake lives there); and Claude Code's working folder (AH-2.1),
/// the one it starts in, null for <see cref="DefaultWorkingFolder"/>. Read again at every use, since another window
/// may have changed it (AH-D5), as the setting of axKit Tools is.
/// </summary>
public sealed class AiSettings
{
    public bool Enabled { get; set; }

    public List<string> Folders { get; set; } = [];

    public string? Model { get; set; }

    public string? ClaudePath { get; set; }

    /// <summary>The folder Claude Code starts in (AH-2.1), where its CLAUDE.md, its settings and its memory live; null for the default.</summary>
    public string? WorkingFolder { get; set; }

    /// <summary>
    /// Documents\axKit\Claude, a folder of Claude's own in axKit's folder of what the user keeps (AH-D6; bundle AX-5.11,
    /// the maintainer's choice of 2026-11-23), made when first needed; for someone whose Documents\axKit Claude, the
    /// earlier default, is there and the new folder is not, that folder still. Under a test run's own home.
    /// </summary>
    public static string DefaultWorkingFolder =>
        WorkingFolderFor(AppPaths.UserFolder, Path.Combine(Path.GetDirectoryName(AppPaths.UserFolder)!, "axKit Claude"), Directory.Exists);

    /// <summary>The rule of <see cref="DefaultWorkingFolder"/>, pure: <c>Claude</c> in the user's axKit folder, unless only the earlier folder is there.</summary>
    public static string WorkingFolderFor(string userFolder, string earlier, Func<string, bool> exists)
    {
        var now = Path.Combine(userFolder, "Claude");
        return !exists(now) && exists(earlier) ? earlier : now;
    }

    /// <summary>The working folder as a full path: the file's, or the default.</summary>
    public string ResolvedWorkingFolder() => WorkingFolder is null ? DefaultWorkingFolder : Path.GetFullPath(WorkingFolder);

    /// <summary>
    /// What is said when the working folder cannot be made (ai-help.md AH-2.1, bundle AX-7.3e, the maintainer's decision
    /// of 2026-12-21): one fixed sentence after the sound of a failure, by a Windows notification from a hotkey window
    /// out of sight (axHelp's keys); the reason, whose text names the folder's path, goes to the log alone.
    /// </summary>
    public const string WorkingFolderNotMade = "Claude's working folder could not be made; the log says why";

    /// <summary>The working folder, made when it is missing; throws as <see cref="Directory.CreateDirectory(string)"/> does.</summary>
    public string EnsureWorkingFolder()
    {
        var folder = ResolvedWorkingFolder();
        Directory.CreateDirectory(folder); // Data written, ai-working-folder: the AI help's working folder.
        return folder;
    }

    /// <summary>The folder the file was read from, which a relative <see cref="ClaudePath"/> is taken from.</summary>
    [JsonIgnore]
    public string Folder { get; private set; } = string.Empty;

    public static string DefaultPath => AppPaths.AiHelpFile;

    /// <summary>The settings as the file holds them now, put in order (<see cref="InOrder"/>).</summary>
    public static AiSettings Load(string path, out string? error) => InOrder(path, SettingsFile.Load<AiSettings>(path, out error));

    /// <summary>One change of the file (AX-5.7, <see cref="SettingsFile.Change{T}"/>), made on its settings put in order; false when nothing was written.</summary>
    public static bool Change(string path, Action<AiSettings> change) => SettingsFile.Change<AiSettings>(path, settings => change(InOrder(path, settings))); // Data written, ai-help-settings: the AI help's settings file.

    /// <summary>The settings as read, with the folder they came from and their texts trimmed. The file is plain data (bundle AX-5.6): what it says is used.</summary>
    private static AiSettings InOrder(string path, AiSettings settings)
    {
        settings.Folder = Path.GetDirectoryName(path) ?? string.Empty;
        settings.Sanitize();
        return settings;
    }

    /// <summary>Claude Code's program file: the one named here, made absolute from the settings folder, or the one axChatCloud would find; null when there is none.</summary>
    public string? FindClaude() => ClaudeCodeProgram.Find(ResolvedClaudePath());

    /// <summary>The path to search first, or null for the usual search.</summary>
    public string? ResolvedClaudePath() =>
        ClaudePath is null ? null : Path.IsPathRooted(ClaudePath) ? ClaudePath : Path.Combine(Folder, ClaudePath);

    private void Sanitize()
    {
        Folders = (Folders ?? [])
            .Select(folder => (folder ?? string.Empty).Trim())
            .Where(folder => folder.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        Model = string.IsNullOrWhiteSpace(Model) ? null : Model.Trim();
        ClaudePath = string.IsNullOrWhiteSpace(ClaudePath) ? null : ClaudePath.Trim();
        WorkingFolder = string.IsNullOrWhiteSpace(WorkingFolder) ? null : WorkingFolder.Trim();
    }
}
