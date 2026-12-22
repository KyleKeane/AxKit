using AxKit.Core;

namespace AxFile.Core;

/// <summary>
/// Everything axFile remembers between runs (SPEC.md AF-8.1), in <c>%APPDATA%\AxKit\axFile.json</c> through the bundle's
/// <see cref="SettingsFile"/>: the font, the update check and the window's place from <see cref="WindowSettings"/>,
/// plus the last folder, the recent folders, the bookmarks, whether hidden entries show, the sort order and the user's
/// own programs. A missing or unreadable file falls back to the defaults; the player's keys of an older file (speed,
/// seekSeconds, sayEachFile) are axMedia's now and are ignored here.
/// </summary>
public sealed class FileSettings : WindowSettings
{

    /// <summary>The folder the window showed last, for the start without a path.</summary>
    public string? LastFolder { get; set; }

    /// <summary>The folders opened by command (the start, Open folder, the address field, a bookmark, a recent item, the close), newest first, for Folder → Open recent folder.</summary>
    public List<string> RecentFolders { get; set; } = [];

    /// <summary>Hidden and system entries in the list (AF-2.2); off, as in File Explorer.</summary>
    public bool ShowHidden { get; set; }

    /// <summary>Entries whose name starts with a period (.git, .env) in the list (AF-2.2); off.</summary>
    public bool ShowDotFiles { get; set; }

    /// <summary>The list's order (AF-3.8), kept for the next folder and the next window.</summary>
    public SortBy SortBy { get; set; } = SortBy.Name;

    /// <summary>
    /// Where the window's focus is when it starts (AF-2.1a, Options → Start in; the maintainer's ask of
    /// 2026-12-22): the folder list, the default, or the address field. Read at the window's start alone; a file
    /// without it, or with a value not understood, is the list.
    /// </summary>
    public StartPlace StartIn { get; set; } = StartPlace.List;

    /// <summary>
    /// The bookmarks: the folders and files the user pinned with Ctrl+Space (AF-3.9), in the order added, for Ctrl+B's
    /// list and Navigation → Bookmarks, both by name (AF-9.1); the entries of an older version are all folders, and
    /// stay as they are. The member keeps its name of the time they were favorites (renamed bookmarks on 2026-12-20,
    /// the maintainer's word), "favorites" in the file, so that every file written before reads as it is and nothing
    /// new is written for the rename; the order added is kept in the file and shown nowhere.
    /// </summary>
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

        if (!Enum.IsDefined(StartIn))
        {
            StartIn = StartPlace.List;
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
    /// Ctrl+Space on the selected entries (AF-3.9, the maintainer's ask of 2026-12-19): the favorites after it, from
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

    /// <summary>What a change of the bookmarks says (AF-3.9): "Added to Bookmarks" and "Removed from Bookmarks" for one, "Added 3 to Bookmarks" and "Removed 3 from Bookmarks" for more.</summary>
    public static string BookmarksSaid(bool added, int count) =>
        (added, count == 1) switch
        {
            (true, true) => "Added to Bookmarks",
            (true, false) => $"Added {count} to Bookmarks",
            (false, true) => "Removed from Bookmarks",
            (false, false) => $"Removed {count} from Bookmarks",
        };

    /// <summary>Removes the folder or file from the bookmarks; false when it was not one.</summary>
    public bool RemoveFavorite(string path) =>
        Favorites.RemoveAll(f => SamePath(f, path)) > 0;

    /// <summary>A bookmark's line in Ctrl+B's list and its name there (AF-9.1): its name alone, "Music", "notes.txt" (F8 says the full path); a drive's or a share's root by its path. Made from the path alone, never the disk.</summary>
    public static string BookmarkLine(string path)
    {
        var name = PathName.Of(path);
        return name.Length == 0 ? path : name;
    }

    /// <summary>
    /// The bookmarks Ctrl+B lists (AF-9.1; the maintainer's answer of 2026-12-20: "By name"): those whose name
    /// (<see cref="BookmarkLine"/>) holds every word of <paramref name="typed"/>, as the command palette's field filters
    /// (<see cref="TextMatch"/>: case and accents ignored, the names starting with the first word first, then those
    /// with a word starting with it, then the rest), and within each by name in the folder list's natural order
    /// (<see cref="NaturalOrder"/>), two of one name by their paths. With nothing typed, every bookmark by name. The
    /// paths, in the list's order; the list given is not changed.
    /// </summary>
    public static IReadOnlyList<string> BookmarksByName(IReadOnlyList<string> bookmarks, string typed)
    {
        var words = TextMatch.Words(typed);
        return [.. bookmarks
            .Select(path => (Path: path, Name: BookmarkLine(path), Rank: TextMatch.Rank(TextMatch.Fold(BookmarkLine(path)), words)))
            .Where(bookmark => bookmark.Rank is not null)
            .OrderBy(bookmark => bookmark.Rank)
            .ThenBy(bookmark => bookmark.Name, NaturalOrder.Instance)
            .ThenBy(bookmark => bookmark.Path, StringComparer.OrdinalIgnoreCase)
            .Select(bookmark => bookmark.Path)];
    }

    /// <summary>
    /// Where Enter on a bookmark goes (AF-9.1), once the window has asked on a task whether it is a file: a file is
    /// shown in its folder, selected (a bookmark is a place: nothing is opened); a folder, or a bookmark that is
    /// neither any more, is shown itself (a gone one gives the "Folder not found" notice and its nearest parent).
    /// </summary>
    public static (string Folder, string? Select) FavoritePlace(string favorite, bool isFile) =>
        isFile && Path.GetDirectoryName(favorite) is { Length: > 0 } folder ? (folder, Path.GetFileName(favorite)) : (favorite, null);

    /// <summary>The choices of Options → Start in (AF-2.1a), in the menu's order, each with its item's words.</summary>
    public static IReadOnlyList<(StartPlace Place, string Text)> StartChoices { get; } =
        [(StartPlace.List, "The &list"), (StartPlace.AddressField, "The &address field")];

    /// <summary>What a choice of Start in says (AF-2.1a): where the next start opens, since the window that is open stays as it started.</summary>
    public static string StartInSaid(StartPlace place) =>
        place == StartPlace.AddressField ? "From the next start, axFile starts in the address field" : "From the next start, axFile starts in the list";
}

/// <summary>Where axFile's window has the focus as it starts (<see cref="FileSettings.StartIn"/>): "list" or "addressField" in the file.</summary>
public enum StartPlace
{
    /// <summary>The folder list, on the entry the start lands on; the default.</summary>
    List,

    /// <summary>The address field, the folder's whole path selected, as Alt+D leaves it.</summary>
    AddressField,
}

/// <summary>What Ctrl+Space on the selected entries makes of the bookmarks (<see cref="FileSettings.ToggleMany"/>): the bookmarks after it, whether entries were added or taken out, how many, and the first added, null after a removal.</summary>
public sealed record FavoritesChange(List<string> Favorites, bool Added, int Count, string? FirstAdded);
