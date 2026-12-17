using System.Globalization;
using AxKit.Core;

namespace AxPass.Core;

/// <summary>
/// Copies of the database kept against a corrupted or wrongly changed file (docs/axPass/SPEC.md PW-4.5, the user's
/// ask of 2026-10-24): the <c>.kdbx</c> file as it is, encrypted as it is, copied into a folder beside it ("mine
/// backups" next to mine.kdbx, the user's choice, so that a synced database's backups sync too), named with the time,
/// the newest <see cref="Keep"/> kept. A backup opens like any database, with the same master password.
/// </summary>
public static class Backups
{
    public const int Keep = 20;

    private const string TimeFormat = "yyyy-MM-dd HH-mm-ss";

    /// <summary>"C:\Vault\mine backups" for C:\Vault\mine.kdbx.</summary>
    public static string FolderFor(string database) =>
        Path.Combine(Path.GetDirectoryName(Path.GetFullPath(database))!, PassTree.DatabaseName(database) + " backups");

    /// <summary>The database copied into its backup folder as "mine 2026-10-24 15-30-05.kdbx", the oldest copies past <see cref="Keep"/> deleted; the copy's path.</summary>
    public static string Make(string database, DateTime now)
    {
        var folder = FolderFor(database);
        ToolDoor.WriteFile(folder);
        Directory.CreateDirectory(folder); // Data written, pass-backups: the database's backups.
        var stem = PassTree.DatabaseName(database) + " " + now.ToString(TimeFormat, CultureInfo.InvariantCulture);
        var path = ItemFiles.FreePath(folder, stem, ".kdbx");
        File.Copy(database, path); // Data written, pass-backups: the database's backups.
        foreach (var old in List(database).Skip(Keep))
        {
            // Each copy deleted is judged by its own path: a link among them is followed.
            ToolDoor.WriteFile(old);
            File.Delete(old); // Data written, pass-backups: the database's backups.
        }

        return path;
    }

    /// <summary>The backups of a database, the newest first.</summary>
    public static IReadOnlyList<string> List(string database)
    {
        var folder = FolderFor(database);
        if (!Directory.Exists(folder))
        {
            return [];
        }

        var prefix = PassTree.DatabaseName(database) + " ";
        return Directory.GetFiles(folder, "*.kdbx")
            .Where(file => Path.GetFileName(file).StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            // The time is in the name, so the names' order is the backups' (a copy keeps the database's own write time).
            .OrderByDescending(file => Path.GetFileName(file), StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Whether a command of the tool changes the database, so that a backup comes first.</summary>
    public static bool Changes(string command) => command is KeePassCliTexts.Add or KeePassCliTexts.Edit or KeePassCliTexts.Remove or KeePassCliTexts.RemoveGroup or KeePassCliTexts.MakeGroup or KeePassCliTexts.Move;
}
