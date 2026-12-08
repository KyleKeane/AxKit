using AxKit.Core;

namespace AxTask.Core;

/// <summary>
/// Everything axTask remembers between runs (SPEC.md TK-7), in <c>%APPDATA%\AxKit\axTask.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the font, the update check and the window's place from
/// <see cref="WindowSettings"/>, the top folder, the list open last, whether done tasks are hidden, and the project folders
/// (TK-7b.1). The actions of a list the user accepted are in the bundle's consent file (<see cref="ListActions.Accepted"/>).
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

    /// <summary>
    /// Whether a folder axTask is started on becomes the user's top folder (SPEC.md TK-4.5b): every folder but one in
    /// axKit's own folders (<paramref name="axKitFolders"/>, the path as written: <see cref="ToolPaths.RuleIn"/>'s first
    /// rule), such as the saved reports Help, Your reports opens, which the window shows alone, so that the next plain
    /// start opens the user's own lists.
    /// </summary>
    public static bool KeptAsTopFolder(string folder, IReadOnlyList<string> axKitFolders) => ToolPaths.RuleIn(folder, axKitFolders) != 0;

    /// <summary>
    /// A saved top folder that <see cref="KeptAsTopFolder"/> refuses (one an older axTask's start on the saved reports
    /// wrote) replaced (SPEC.md TK-4.5b): by the first recent top folder the rule keeps, else by none, the default
    /// folder; the list open last is forgotten with it. The folder replaced, or null when the saved one is kept.
    /// </summary>
    public string? MendTopFolder(IReadOnlyList<string> axKitFolders)
    {
        if (Folder is not { } refused || KeptAsTopFolder(refused, axKitFolders))
        {
            return null;
        }

        Folder = RecentFolders.FirstOrDefault(folder => KeptAsTopFolder(folder, axKitFolders));
        LastList = null;
        return refused;
    }

    /// <summary>
    /// Whether the top a window shows (<paramref name="shown"/>: its project or its start folder; null for the user's own
    /// top folder) is a start folder of its own (SPEC.md TK-4.5b): shown by that window alone, neither the user's top
    /// folder (<paramref name="topFolder"/>) nor a project found (<paramref name="projectsFound"/>). Such a window's search
    /// gathers that folder too, and Left at its top stays there, as at the user's own top.
    /// </summary>
    public static bool IsStartFolderOfItsOwn(string? shown, string topFolder, IEnumerable<string> projectsFound) =>
        shown is not null && !SameFolder(shown, topFolder) && !projectsFound.Any(project => SameFolder(project, shown));

    private static bool SameFolder(string one, string other) =>
        Path.TrimEndingDirectorySeparator(one).Equals(Path.TrimEndingDirectorySeparator(other), StringComparison.OrdinalIgnoreCase);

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
        var full = ProjectFolderOf(typed);
        ProjectFolders.Add(full);
        return full;
    }

    /// <summary>The folder a typed or chosen project folder is kept as: full, without its last separator.</summary>
    public static string ProjectFolderOf(string typed) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(typed.Trim().Trim('"')));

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
        // The acceptances of a list's actions are agreements in the consent file (ListActions.Accepted, bundle
        // AX-11.5a): an older file's marks accept nothing and are never written again.
        Retire("acceptedActionKeys");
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
