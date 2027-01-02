using System.Text.Json;

namespace AxKit.Core;

/// <summary>
/// The recent-path lists of the settings files (docs/axKit/SPEC.md AX-9.5: the "Open recent …" submenus, the last
/// repository or folder a window starts on): the newest first, each path once whatever its case, at most
/// <see cref="Max"/>. Every app's settings class keeps its own list property, so that its file keeps its shape, and
/// calls here for the two things done to such a list. Whether a list is added to at all is the bundle's switch, Keep
/// recent files and folders (AX-5.12, <see cref="BundleSettings.KeepRecentLists"/>), and Clear recent files and folders
/// empties every app's list here (<see cref="ClearAll()"/>).
/// </summary>
public static class RecentPaths
{
    /// <summary>What every list is capped at: ten, what a submenu reads comfortably.</summary>
    public const int Max = 10;

    /// <summary>Puts the path at the front of the list, once, and keeps the list to <paramref name="max"/>.</summary>
    public static void Remember(List<string> paths, string path, int max = Max)
    {
        paths.RemoveAll(existing => string.Equals(existing, path, StringComparison.OrdinalIgnoreCase));
        paths.Insert(0, path);
        Trim(paths, max);
    }

    /// <summary>
    /// <see cref="Remember(List{string}, string, int)"/> only while the recent lists are kept (<see cref="Kept"/>): a
    /// list that is not kept is left as it is, neither added to nor emptied (docs/axKit/SPEC.md AX-5.12).
    /// </summary>
    public static void Remember(List<string> paths, string path, bool kept, int max = Max)
    {
        if (kept)
        {
            Remember(paths, path, max);
        }
    }

    /// <summary>
    /// Whether the recent lists are kept (docs/axKit/SPEC.md AX-5.12, the maintainer's answer of 2026-12-25: the recent
    /// files, folders and recently closed windows are histories, off at first, with a clear command): the switch as the
    /// user set it, or, where it was never set, on for an install that already keeps a list (an existing user's state,
    /// kept as axCalc's history was) and off for a fresh one. The bundle's switch reads through it
    /// (<see cref="BundleSettings.KeepsRecentLists(string, Func{bool})"/>).
    /// </summary>
    public static bool Kept(bool? setting, bool keptAlready) => setting ?? keptAlready;

    /// <summary>
    /// The names the recent lists have in the apps' own files (AX-5.12): an editor's recent files (axDown, axJSON,
    /// axRead), the recent folders (axFile, axTerminal, axChatCloud, and axList's recent top folders) and axMedia's
    /// recent files and folders. Each settings class's property is held to this table by its tests; a new recent list
    /// joins here in the same change, so that the clear empties it and an install that keeps one is told.
    /// </summary>
    public static IReadOnlyList<string> ListMembers { get; } = ["recentFiles", "recentFolders", "recent"];

    /// <summary>
    /// How many entries the recent lists of one app's settings file hold (<see cref="ListMembers"/>, any case), from its
    /// text; 0 for null, a text that is no JSON object, and a member that is no list. Reads no file.
    /// </summary>
    public static int CountIn(string? text)
    {
        if (text is null)
        {
            return 0;
        }

        try
        {
            using var document = JsonDocument.Parse(text, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            return document.RootElement.ValueKind != JsonValueKind.Object ? 0 : document.RootElement.EnumerateObject()
                .Where(member => IsListMember(member.Name) && member.Value.ValueKind == JsonValueKind.Array)
                .Sum(member => member.Value.GetArrayLength());
        }
        catch (JsonException)
        {
            // A file that does not read is its app's to report; it holds no list here.
            return 0;
        }
    }

    /// <summary>
    /// Empties the recent lists of one app's settings file (<see cref="ListMembers"/>), everything else in it kept as it
    /// is (AX-5.8), as one change of the file (<see cref="SettingsFile.Change{T}"/>). The number of entries taken out;
    /// 0, and nothing written, for a file that is missing or holds none; null when the file was there and was not
    /// written (the reason logged).
    /// </summary>
    public static int? Clear(string file)
    {
        string text;
        try
        {
            if (!File.Exists(file))
            {
                return 0;
            }

            text = File.ReadAllText(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error("The recent lists could not be read to be cleared: " + Path.GetFileName(file), ex);
            return null;
        }

        if (CountIn(text) == 0)
        {
            return 0;
        }

        var cleared = 0;
        return SettingsFile.Change<RecentListsOfFile>(file, lists => cleared = lists.Empty()) ? cleared : null; // Data written, app-settings: an app's settings file, its recent lists emptied.
    }

    /// <summary>
    /// Options, Clear recent files and folders (AX-5.12): every app's recent lists emptied, in the files
    /// <paramref name="appFiles"/> names (each app's own), and Recently closed's
    /// <paramref name="closedFile"/>; the switch is left as it is. The number of entries taken out, and whether every file
    /// that held one was written.
    /// </summary>
    public static (int Cleared, bool Whole) ClearAll(IEnumerable<string> appFiles, string closedFile)
    {
        var cleared = 0;
        var whole = true;
        foreach (var file in appFiles.Append(closedFile).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var count = file.Equals(closedFile, StringComparison.OrdinalIgnoreCase) ? RecentlyClosed.Clear(file) : Clear(file);
            cleared += count ?? 0;
            whole &= count is not null;
        }

        return (cleared, whole);
    }

    /// <summary>Every app's recent lists and Recently closed emptied, in the bundle's own files (<see cref="ClearAll(IEnumerable{string}, string)"/>).</summary>
    public static (int Cleared, bool Whole) ClearAll() =>
        ClearAll(BundleSettings.AppFileNames().Select(AppPaths.SettingsFile), AppPaths.RecentlyClosedFile);

    /// <summary>What Clear recent files and folders says when it is done: the entries taken out, "Cleared 1 entry of the recent lists", "Cleared 12 entries of the recent lists".</summary>
    public static string ClearedSaid(int cleared) => cleared == 1 ? "Cleared 1 entry of the recent lists" : $"Cleared {cleared} entries of the recent lists";

    /// <summary>What Clear recent files and folders says when there is nothing to clear, without a question.</summary>
    public const string NothingToClear = "No recent files or folders to clear";

    /// <summary>The title of Clear recent files and folders' question.</summary>
    public const string ClearQuestion = "Clear recent files and folders?";

    /// <summary>
    /// The text of Clear recent files and folders' question: how many entries go, from every app's Open recent and the
    /// Window menu's Recently closed, that they cannot be brought back, and that the switch stays as it is.
    /// </summary>
    public static string ClearText(int count, bool keptNow) =>
        (count == 1 ? "The one entry" : $"The {count} entries") + " of every app's recent files and folders and of the Window menu's Recently closed cannot be brought back. "
        + (keptNow ? "Keep recent files and folders stays on: what you open next is kept again." : "Keep recent files and folders stays off: nothing new is kept.");

    /// <summary>What Clear recent files and folders says when a file that held a list could not be written; the log holds why.</summary>
    public const string NotAllCleared = "Some recent lists could not be cleared: their files could not be written.";

    /// <summary>
    /// How many entries the recent lists hold now, in the bundle's own files: every app's (<see cref="CountIn"/>) and
    /// Recently closed's. What the clear's question counts.
    /// </summary>
    public static int CountAll(IEnumerable<string> appFiles, string closedFile) =>
        RecentlyClosed.Read(closedFile).Count + appFiles.Distinct(StringComparer.OrdinalIgnoreCase).Where(file => !file.Equals(closedFile, StringComparison.OrdinalIgnoreCase)).Sum(file => CountIn(ReadOrNull(file)));

    /// <summary>How many entries the recent lists hold now (<see cref="CountAll(IEnumerable{string}, string)"/>), in the bundle's own files.</summary>
    public static int CountAll() => CountAll(BundleSettings.AppFileNames().Select(AppPaths.SettingsFile), AppPaths.RecentlyClosedFile);

    /// <summary>Whether a member of a settings file is one of the recent lists (<see cref="ListMembers"/>), in any case.</summary>
    internal static bool IsListMember(string name) => ListMembers.Contains(name, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// A list as loaded from the file: null becomes empty, every entry that is not a whole path goes
    /// (<see cref="IsWhole"/>), and the list is kept to <paramref name="max"/>. Returns the list to assign back. Only
    /// whole paths are kept so that an entry written into the file by hand or by another program can never be read
    /// as an option by the app it is handed to.
    /// </summary>
    public static List<string> Sanitize(List<string>? paths, int max = Max)
    {
        var list = paths ?? [];
        // Security rule SR-128: A recent list and Recently closed keep and give only a whole path.
        list.RemoveAll(path => !IsWhole(path));
        Trim(list, max);
        return list;
    }

    /// <summary>Whether the text is a whole path: not blank, with its drive or share, as <see cref="Path.IsPathFullyQualified(string)"/> says. "--help", "notes.md" and "\work" are not.</summary>
    public static bool IsWhole(string? path) => !string.IsNullOrWhiteSpace(path) && Path.IsPathFullyQualified(path);

    private static void Trim(List<string> paths, int max)
    {
        if (paths.Count > max)
        {
            paths.RemoveRange(max, paths.Count - max);
        }
    }

    /// <summary>A file's text, or null when it is missing or cannot be read.</summary>
    private static string? ReadOrNull(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

/// <summary>
/// An app's settings file as the clear of its recent lists sees it (<see cref="RecentPaths.Clear"/>): every member as
/// the file holds it, kept and written back (AX-5.8), of which the recent lists alone are emptied.
/// </summary>
internal sealed class RecentListsOfFile
{
    /// <summary>Every member of the file, as it holds it.</summary>
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, JsonElement>? OtherMembers { get; set; }

    /// <summary>Each recent list of the file made empty; the number of entries taken out.</summary>
    public int Empty()
    {
        if (OtherMembers is null)
        {
            return 0;
        }

        var cleared = 0;
        foreach (var name in OtherMembers.Keys.Where(RecentPaths.IsListMember).ToList())
        {
            if (OtherMembers[name].ValueKind == JsonValueKind.Array)
            {
                cleared += OtherMembers[name].GetArrayLength();
                OtherMembers[name] = JsonSerializer.SerializeToElement(Array.Empty<string>());
            }
        }

        return cleared;
    }
}
