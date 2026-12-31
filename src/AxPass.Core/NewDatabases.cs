using AxKit.Core;

namespace AxPass.Core;

/// <summary>
/// The file of a new database put where the user named it (docs/axPass/SPEC.md PW-4.1a): the tool makes it under a
/// name of its own beside that place, and only a made one takes the place. A database already there is copied into its
/// backups first (<see cref="Backups.Make"/>), so that a tool that fails, or a computer that stops, never costs it.
/// </summary>
public static class NewDatabases
{
    /// <summary>
    /// Has <paramref name="create"/> make the database at the path it is given, and puts it at <paramref name="path"/>
    /// when that succeeded. When it failed, or the file cannot be put in place, what was half made is deleted, and a
    /// database already at <paramref name="path"/> is as it was.
    /// </summary>
    public static CliResult Make(string path, DateTime now, Func<string, CliResult> create)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        var made = ItemFiles.FreePath(folder, PassTree.DatabaseName(path) + " (being made)", ".kdbx");
        ToolDoor.WriteFile(path, made);
        try
        {
            var result = create(made);
            if (result.Succeeded)
            {
                if (File.Exists(path))
                {
                    Backups.Make(path, now);
                }

                File.Move(made, path, overwrite: true); // Data written, pass-database: the new database takes the place the user named.
            }

            return result;
        }
        finally
        {
            File.Delete(made); // Data written, pass-database: what a failed making left; nothing is there after a good one.
        }
    }
}
