namespace AxKit.Core;

/// <summary>A file or folder a window of the bundle held when it closed or replaced it: the app's name and the path; an empty path for an app that holds none (axProcess), reopened by its name alone.</summary>
public sealed record ClosedItem(string App, string Path);

/// <summary>The shape of the file: one list, the newest first.</summary>
internal sealed class RecentlyClosedList
{
    public List<ClosedItem> Items { get; set; } = [];

    /// <summary>The members of the file this version does not know, kept and written back (AX-5.8).</summary>
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? OtherMembers { get; set; }
}

/// <summary>
/// The Recently closed list of the Window menu (docs/axKit/SPEC.md AX-9.4): the last ten files and folders the windows of
/// every app held when they closed or swapped them, in one file for the bundle (<see cref="AppPaths.RecentlyClosedFile"/>,
/// AX-5.1). A window calls <see cref="Remember"/> when it closes or replaces its file; the menu calls <see cref="Load"/>
/// when it opens. The file is changed through <see cref="SettingsFile.Change{T}"/>, by one window at a time, and only
/// whole paths are kept in it and read from it. Nothing is added while the bundle's Keep recent files and folders is
/// off (AX-5.12), and Clear recent files and folders empties it (<see cref="Clear"/>). Tested in <c>tests/AxKit.Tests</c>.
/// </summary>
public static class RecentlyClosed
{
    public const int Capacity = RecentPaths.Max;

    /// <summary>The list with the item at the front and its earlier entry, same app and path, gone; at most <see cref="Capacity"/> entries.</summary>
    public static IReadOnlyList<ClosedItem> Add(IReadOnlyList<ClosedItem> items, ClosedItem item) =>
        [item, .. items.Where(i => !Same(i, item)).Take(Capacity - 1)];

    /// <summary>
    /// What the list keeps of what a closing window held (MC-4.6): the path for a standard app; for a sensitive one
    /// (<see cref="App.Sensitive"/>) an empty path, so that its row is the app's name alone in the Window menu, in axOpen
    /// and in the file, and reopens the app as its own start does (axPass on its last database), never naming the
    /// database.
    /// </summary>
    public static string PathKept(bool sensitive, string path) => sensitive ? string.Empty : path;

    /// <summary>
    /// Puts the app's file or folder at the front of the bundle's list while the bundle's switch keeps the recent lists
    /// (Keep recent files and folders, AX-5.12, <see cref="BundleSettings.KeepsRecentLists()"/>, read now); with it off,
    /// nothing is written. A file that cannot be written is logged and nothing else.
    /// </summary>
    public static void Remember(string app, string path) => Remember(AppPaths.RecentlyClosedFile, app, path, BundleSettings.KeepsRecentLists());

    /// <summary>
    /// <see cref="Remember(string, string, string)"/> only while <paramref name="kept"/> (the bundle's switch, AX-5.12):
    /// not kept, the list is left as it is, nothing is written, and false is returned.
    /// </summary>
    public static bool Remember(string file, string app, string path, bool kept) => kept && Remember(file, app, path);

    /// <summary>
    /// Puts the app's file or folder at the front of the list in <paramref name="file"/>; false when nothing was
    /// written. The switch is the caller's to have asked (<see cref="Remember(string, string, string, bool)"/>). A path
    /// that is not whole is not kept (<see cref="Keeps"/>). One writer at a time:
    /// one change of the file (<see cref="SettingsFile.Change{T}"/>), so that two windows closing in the same instant
    /// both end up on the list; one that does not get its turn in time writes nothing, logs it and never hangs.
    /// </summary>
    public static bool Remember(string file, string app, string path)
    {
        var item = new ClosedItem(app, path);
        if (!Keeps(item))
        {
            Log.Info("The recently closed list keeps whole paths only: an entry was not kept");
            return false;
        }

        return SettingsFile.Change<RecentlyClosedList>(file, list => list.Items = [.. Add(Kept(list), item)]); // Data written, recently-closed: the files and folders closed lately.
    }

    /// <summary>
    /// Options, Clear recent files and folders (AX-5.12): the list in <paramref name="file"/> emptied, the members of the
    /// file this version does not know kept (AX-5.8), as one change of the file. The number of entries taken out (those
    /// the list keeps, <see cref="Read"/>); 0, and nothing written, for a file that is missing or holds none; null when
    /// the file was not written (the reason logged).
    /// </summary>
    public static int? Clear(string file)
    {
        if (!File.Exists(file) || SettingsFile.Load<RecentlyClosedList>(file, out _).Items is not { Count: > 0 })
        {
            return 0;
        }

        var cleared = 0;
        return SettingsFile.Change<RecentlyClosedList>(file, list => // Data written, recently-closed: the files and folders closed lately, emptied.
        {
            cleared = Kept(list).Count;
            list.Items = [];
        }) ? cleared : null;
    }

    /// <summary>
    /// Whether an entry is one the list keeps: an app's name, and a path that is whole
    /// (<see cref="RecentPaths.IsWhole"/>) or empty, which is an app that holds no file. Anything else in the file
    /// was not written by a window, and a menu item must never hand it to an app, where text such as "--secret"
    /// would be read as an option.
    /// </summary>
    public static bool Keeps(ClosedItem? item) =>
        // Security rule SR-128: A recent list and Recently closed keep and give only a whole path.
        item is { App: not null, Path: not null } && !string.IsNullOrWhiteSpace(item.App) && (item.Path.Length == 0 || RecentPaths.IsWhole(item.Path));

    /// <summary>The list for the menu: the entries whose file or folder still exists, the newest first; one on a share is listed without the check, which could wait for the network (<see cref="LocalPaths"/>).</summary>
    public static IReadOnlyList<ClosedItem> Load() =>
        Read(AppPaths.RecentlyClosedFile).Where(i => i.Path.Length == 0 || LocalPaths.ExistsQuickly(i.Path, path => File.Exists(path) || Directory.Exists(path))).ToList();

    /// <summary>The entries of the file the list keeps (<see cref="Keeps"/>), the newest first.</summary>
    public static IReadOnlyList<ClosedItem> Read(string file) => Kept(SettingsFile.Load<RecentlyClosedList>(file, out _));

    /// <summary>
    /// The entries of a file as the list keeps them, at every read and before every write: those <see cref="Keeps"/>
    /// takes, a sensitive app's without its path whatever the file holds (<see cref="PathKept"/>), and of equal
    /// entries the first alone.
    /// </summary>
    private static IReadOnlyList<ClosedItem> Kept(RecentlyClosedList list)
    {
        var kept = new List<ClosedItem>();
        foreach (var item in (list.Items ?? []).Where(Keeps))
        {
            var entry = item with { Path = PathKept(Dispatch.ByName(item.App)?.Sensitive == true, item.Path) };
            if (!kept.Any(other => Same(other, entry)))
            {
                kept.Add(entry);
            }
        }

        return kept;
    }

    /// <summary>"notes.md, axDown, C:\notes\notes.md", "myproject, axChatCloud, C:\src\myproject": as the window's own title was (AX-9.5, AX-9.6); an app that holds no file (axProcess) by its name alone.</summary>
    public static string Title(ClosedItem item) =>
        AxKitWindows.Title(Dispatch.ByName(item.App)?.Name ?? item.App, item.Path.Length == 0 ? null : Opened.At(item.Path));

    /// <summary>Whether two entries are one: the same app, its name in any case (<see cref="Dispatch.ByName"/>), and the same path.</summary>
    private static bool Same(ClosedItem a, ClosedItem b) =>
        string.Equals(PresentName(a.App), PresentName(b.App), StringComparison.OrdinalIgnoreCase) && string.Equals(a.Path, b.Path, StringComparison.OrdinalIgnoreCase);

    /// <summary>The name of the app an entry names, as the app spells it, or the word as it stands for no app.</summary>
    private static string PresentName(string app) => Dispatch.ByName(app)?.Name ?? app;
}
