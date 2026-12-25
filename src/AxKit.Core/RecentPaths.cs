namespace AxKit.Core;

/// <summary>
/// The recent-path lists of the settings files (docs/axKit/SPEC.md AX-9.5: the "Open recent …" submenus, the last
/// repository or folder a window starts on): the newest first, each path once whatever its case, at most
/// <see cref="Max"/>. Every app's settings class keeps its own list property, so that its file keeps its shape, and
/// calls here for the two things done to such a list.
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
    /// files, folders and recently closed windows are histories, off at first, each with a clear command): the switch
    /// as the user set it, or, where it was never set, on for an install that already keeps a list (an existing user's
    /// state, kept as axCalc's history was) and off for a fresh one. The shared rule of the switch, which the windows'
    /// wiring is still to follow.
    /// </summary>
    public static bool Kept(bool? setting, bool keptAlready) => setting ?? keptAlready;

    /// <summary>
    /// A list as loaded from the file: null becomes empty, every entry that is not a whole path goes
    /// (<see cref="IsWhole"/>), and the list is kept to <paramref name="max"/>. Returns the list to assign back. Only
    /// whole paths are kept so that an entry written into the file by hand or by another program can never be read
    /// as an option by the app it is handed to.
    /// </summary>
    public static List<string> Sanitize(List<string>? paths, int max = Max)
    {
        var list = paths ?? [];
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
}
