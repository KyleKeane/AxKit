using AxKit.Core;

namespace AxFile.Core;

/// <summary>
/// Everything axFile remembers between runs (SPEC.md AF-8.1), in <c>%APPDATA%\AxKit\axFile.json</c> through the bundle's
/// <see cref="SettingsFile"/>: the font, the update check and the window's place from <see cref="WindowSettings"/>,
/// plus the last folder, the recent folders, the favorites, whether hidden entries show, the sort order and the user's
/// own programs. A missing or unreadable file falls back to the defaults; the player's keys of an older file (speed,
/// seekSeconds, sayEachFile) are axMedia's now and are ignored here.
/// </summary>
public sealed class FileSettings : WindowSettings
{

    /// <summary>The folder the window showed last, for the start without a path.</summary>
    public string? LastFolder { get; set; }

    /// <summary>The folders opened by command (the start, Open folder, Go to folder, a recent item, the close), newest first, for Folder → Open recent folder.</summary>
    public List<string> RecentFolders { get; set; } = [];

    /// <summary>Hidden and system entries in the list (AF-2.2); off, as in File Explorer.</summary>
    public bool ShowHidden { get; set; }

    /// <summary>Entries whose name starts with a period (.git, .env) in the list (AF-2.2); off.</summary>
    public bool ShowDotFiles { get; set; }

    /// <summary>The list's order (AF-3.8), kept for the next folder and the next window.</summary>
    public SortBy SortBy { get; set; } = SortBy.Name;

    /// <summary>The folders and files the user pinned with Ctrl+D (AF-3.9), in the order added, for the Favorites list and Navigation → Favorites; the entries of an older version are all folders, and stay as they are.</summary>
    public List<string> Favorites { get; set; } = [];

    /// <summary>The user's own programs and scripts of Open with a custom program ▸ (AF-4.11), in the order added.</summary>
    public List<UserProgram> Programs { get; set; } = [];

    public static string DefaultPath => AppPaths.SettingsFile("axFile");

    public static FileSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<FileSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<FileSettings>(path, change, sanitize: settings => settings.Sanitize()); // Data written, app-settings: axFile's settings file, its favorites and recent folders among them.

    /// <summary>Puts the folder at the front of <see cref="RecentFolders"/>, once, keeps the list to <see cref="RecentPaths.Max"/>, and makes it the last folder.</summary>
    public void RememberFolder(string folder)
    {
        LastFolder = folder;
        RecentPaths.Remember(RecentFolders, folder);
    }

    private void Sanitize()
    {
        SanitizeWindow();
        RecentFolders = RecentPaths.Sanitize(RecentFolders);
        if (string.IsNullOrWhiteSpace(LastFolder))
        {
            LastFolder = null;
        }

        Programs ??= [];
        Programs.RemoveAll(program => string.IsNullOrWhiteSpace(program?.Name) || string.IsNullOrWhiteSpace(program?.Path));
        if (!Enum.IsDefined(SortBy))
        {
            SortBy = SortBy.Name;
        }

        Favorites ??= [];
        Favorites.RemoveAll(string.IsNullOrWhiteSpace);
        Favorites = Favorites.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Whether the folder or file is a favorite (AF-3.9), in any case, a separator at its end or not (<see cref="SamePath"/>).</summary>
    public bool IsFavorite(string path) => Favorites.Any(f => SamePath(f, path));

    /// <summary>Whether two paths name the same favorite: any case, a separator at the end left out ("C:\Music\" is "c:\music"; a drive's root keeps its own).</summary>
    public static bool SamePath(string a, string b) => string.Equals(FavoriteKey(a), FavoriteKey(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>A path as the favorites compare it: a separator at its end left out, a drive's root kept whole.</summary>
    public static string FavoriteKey(string path) => Path.TrimEndingDirectorySeparator(path);

    /// <summary>The favorites as a set to ask of each row of a folder (AF-3.9: the word in the row), each by its <see cref="FavoriteKey"/>, in any case: one look per row, never the disk.</summary>
    public HashSet<string> FavoriteKeys() => new(Favorites.Select(FavoriteKey), StringComparer.OrdinalIgnoreCase);

    /// <summary>Adds the folder or file to the favorites, or removes it when it is one; true when it was added.</summary>
    public bool ToggleFavorite(string path)
    {
        if (IsFavorite(path))
        {
            Favorites.RemoveAll(f => SamePath(f, path));
            return false;
        }

        Favorites.Add(path);
        return true;
    }

    /// <summary>
    /// Ctrl+D on the selected entries (AF-3.9, the maintainer's ask of 2026-12-19): the favorites after it, from
    /// <paramref name="favorites"/> and the selected entries' <paramref name="paths"/> in the order shown. Those that are
    /// no favorite yet are added after the others, in that order; when every one is a favorite already, they are all
    /// taken out. Compared by <see cref="SamePath"/>; one entry is the one entry's toggle. Nothing is changed in the
    /// lists given.
    /// </summary>
    public static FavoritesChange ToggleMany(IReadOnlyList<string> favorites, IReadOnlyList<string> paths)
    {
        var adding = new List<string>();
        foreach (var path in paths)
        {
            if (!favorites.Any(favorite => SamePath(favorite, path)) && !adding.Any(added => SamePath(added, path)))
            {
                adding.Add(path);
            }
        }

        if (adding.Count > 0)
        {
            return new FavoritesChange([.. favorites, .. adding], Added: true, adding.Count, adding[0]);
        }

        var removed = favorites.Where(favorite => paths.Any(path => SamePath(favorite, path))).ToList();
        return new FavoritesChange([.. favorites.Where(favorite => !removed.Contains(favorite))], Added: false, removed.Count, null);
    }

    /// <summary>What a change of the favorites by Ctrl+D says (AF-3.9): "Added to Favorites" and "Removed from Favorites" for one, "Added 3 to Favorites" and "Removed 3 from Favorites" for more.</summary>
    public static string FavoritesSaid(bool added, int count) =>
        (added, count == 1) switch
        {
            (true, true) => "Added to Favorites",
            (true, false) => $"Added {count} to Favorites",
            (false, true) => "Removed from Favorites",
            (false, false) => $"Removed {count} from Favorites",
        };

    /// <summary>Removes the folder or file from the favorites (Delete in the Favorites list, AF-9.1); false when it was not one.</summary>
    public bool RemoveFavorite(string path) =>
        Favorites.RemoveAll(f => SamePath(f, path)) > 0;

    /// <summary>A favorite's line in the Favorites list (AF-9.1): its name, then its full path, "Music (C:\Music)", "notes.txt (C:\Docs\notes.txt)"; a drive's or a share's root by its path alone. Made from the path alone, never the disk.</summary>
    public static string FavoriteLine(string path)
    {
        var name = PathName.Of(path);
        return name.Length == 0 || string.Equals(name, path, StringComparison.OrdinalIgnoreCase) ? path : $"{name} ({path})";
    }

    /// <summary>
    /// Where Enter on a favorite goes (AF-9.1), once the window has asked on a task whether it is a file: a file is
    /// shown in its folder, selected (a favorite is a place: nothing is opened); a folder, or a favorite that is
    /// neither any more, is shown itself (a gone one gives the "Folder not found" notice and its nearest parent).
    /// </summary>
    public static (string Folder, string? Select) FavoritePlace(string favorite, bool isFile) =>
        isFile && Path.GetDirectoryName(favorite) is { Length: > 0 } folder ? (folder, Path.GetFileName(favorite)) : (favorite, null);
}

/// <summary>What Ctrl+D on the selected entries makes of the favorites (<see cref="FileSettings.ToggleMany"/>): the favorites after it, whether entries were added or taken out, how many, and the first added (to select in the Favorites list), null after a removal.</summary>
public sealed record FavoritesChange(List<string> Favorites, bool Added, int Count, string? FirstAdded);
