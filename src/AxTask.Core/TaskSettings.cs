using AxKit.Core;

namespace AxTask.Core;

/// <summary>
/// Everything axTask remembers between runs (SPEC.md TK-7), in <c>%APPDATA%\AxKit\axTask.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the font, the update check and the window's place from
/// <see cref="WindowSettings"/>, the top folder, the list open last, whether done tasks are hidden, and the project folders
/// (TK-7b.1).
/// </summary>
public sealed class TaskSettings : WindowSettings
{
    /// <summary>The top folder of lists; null for <see cref="ItemFolder.DefaultFolder"/>.</summary>
    public string? Folder { get; set; }

    /// <summary>The list open last, from the top folder ("Home", "Work\Course plan"), opened again at the next start; null for the top.</summary>
    public string? LastList { get; set; }

    public bool HideDone { get; set; }

    /// <summary>
    /// The folders axTask looks in for the user's other folders of lists (SPEC.md TK-7b.1, TK-D6): none by default; each a
    /// full path, kept in the order added.
    /// </summary>
    public List<string> ProjectFolders { get; set; } = [];

    /// <summary>The top folders used lately, the newest first, each a full path, at most <see cref="RecentPaths.Max"/> (SPEC.md TK-4.5a): Session, Recent top folders.</summary>
    public List<string> RecentFolders { get; set; } = [];

    /// <summary>Puts the folder at the front of <see cref="RecentFolders"/>, once.</summary>
    public void RememberFolder(string folder) => RecentPaths.Remember(RecentFolders, Path.TrimEndingDirectorySeparator(folder));

    /// <summary>Why a typed path cannot be a new project folder (TK-7b.1): blank, not a full path, not there, the top folder or inside it, or there already; null when it can.</summary>
    public string? RefusedProjectFolder(string typed)
    {
        var path = typed.Trim().Trim('"');
        if (path.Length == 0)
        {
            return "Type the folder's path";
        }

        if (!Path.IsPathFullyQualified(path))
        {
            return "Type the whole path, from the drive, such as D:\\Projects";
        }

        if (!Directory.Exists(path))
        {
            return "No folder is there: " + path;
        }

        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        // TK-7b.5: the top folder is never a project, so a project folder in it would find nothing.
        if (Projects.Inside(full, TopFolder))
        {
            return full.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(TopFolder)), StringComparison.OrdinalIgnoreCase)
                ? "That is your own top folder: its lists show at the top already"
                : "That is inside your own top folder: its lists show at the top already";
        }

        return ProjectFolders.FirstOrDefault(folder => folder.Equals(full, StringComparison.OrdinalIgnoreCase)) is { } there ? PathName.Of(there) + " is a project folder already" : null;
    }

    /// <summary>The folder added as a full path without a trailing separator; the path added is returned.</summary>
    public string AddProjectFolder(string typed)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(typed.Trim().Trim('"')));
        ProjectFolders.Add(full);
        return full;
    }

    /// <summary>The most acceptances kept (TK-7a.3): the newest; beyond them the oldest goes, and its key asks once more.</summary>
    public const int MaxAcceptedActionKeys = 500;

    /// <summary>
    /// The actions of a list that the user accepted (<see cref="ConfiguredAction.AsksFirst"/> by a second press, a
    /// program by its question; SPEC.md TK-7a.3, docs/axTask/forms-framework.md AF-7.2), the newest last: each the
    /// mark of <see cref="ListActions.MarkText"/> (<see cref="Mark"/>), so that nothing of a list is readable from
    /// this file. The file is plain data (bundle AX-5.6): a mark it holds is an acceptance, whoever wrote it.
    /// </summary>
    public List<string> AcceptedActionKeys { get; set; } = [];

    /// <summary>The mark an acceptance is kept as: SHA-256 of the text, as hex.</summary>
    public static string Mark(string markText) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(markText))).ToLowerInvariant();

    /// <summary>
    /// Whether an action of a list was accepted (docs/axTask/forms-framework.md AF-7.2): <paramref name="markText"/>
    /// is <see cref="ListActions.MarkText"/>, the list's folder and the whole action as the file holds it, so that any
    /// change to the action is not accepted.
    /// </summary>
    public bool AcceptsAction(string markText) => AcceptedActionKeys.Contains(Mark(markText));

    /// <summary>The action is accepted from now on; false when it was already.</summary>
    public bool AcceptAction(string markText)
    {
        var mark = Mark(markText);
        if (AcceptedActionKeys.Contains(mark))
        {
            return false;
        }

        AcceptedActionKeys.Add(mark);
        if (AcceptedActionKeys.Count > MaxAcceptedActionKeys)
        {
            AcceptedActionKeys.RemoveRange(0, AcceptedActionKeys.Count - MaxAcceptedActionKeys);
        }

        return true;
    }

    public static string DefaultPath => AppPaths.SettingsFile("axTask");

    /// <summary>The top folder in use: the chosen one, or the default.</summary>
    public string TopFolder => Folder ?? ItemFolder.DefaultFolder;

    public static TaskSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<TaskSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<TaskSettings>(path, settings => { settings.Sanitize(); change(settings); });

    private void Sanitize()
    {
        SanitizeWindow();
        AcceptedActionKeys = [.. (AcceptedActionKeys ?? []).Where(mark => !string.IsNullOrWhiteSpace(mark)).Distinct().TakeLast(MaxAcceptedActionKeys)];
        if (string.IsNullOrWhiteSpace(Folder))
        {
            Folder = null;
        }

        // TK-7b.1: a project folder is a full path, once; a blank, relative or repeated one is dropped.
        var folders = new List<string>();
        foreach (var folder in ProjectFolders ?? [])
        {
            if (!string.IsNullOrWhiteSpace(folder) && Path.IsPathFullyQualified(folder.Trim()) && !folders.Contains(folder.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                folders.Add(folder.Trim());
            }
        }

        ProjectFolders = folders;
        RecentFolders = RecentPaths.Sanitize(RecentFolders);

        if (string.IsNullOrWhiteSpace(LastList) || LastList.Contains("..", StringComparison.Ordinal) || Path.IsPathRooted(LastList))
        {
            LastList = null;
        }
    }
}
