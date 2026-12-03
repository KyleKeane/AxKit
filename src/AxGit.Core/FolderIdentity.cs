namespace AxGit.Core;

/// <summary>
/// Which folder a repository's <c>.git</c> is, beyond its path (SPEC.md AG-1.6): the name of its volume's file
/// system, the volume's serial number and the entry's file ID, read by <see cref="RepositoryFiles.Identity"/>, and
/// whether it lies on another computer (<paramref name="Remote"/>, a share, told by the handle). The answer to the
/// question is kept with it, as the mark of the repository's agreement in the consent file (<see cref="GitTrust.Keep"/>), so that another repository
/// put at the same path (a folder moved there, a clone made again) is asked about as a new one.
/// </summary>
public sealed record FolderIdentity(string FileSystem, string Volume, string FileId, bool Remote = false)
{
    /// <summary>
    /// Whether an identity lasts between openings: the file system is NTFS or ReFS, which give every folder an ID of
    /// its own for as long as it exists, and the folder is on this computer. Any other (FAT, FAT32, exFAT, UDF) gives IDs
    /// that may change or come again, and a share's server says what it likes whatever file system it reports, so no
    /// answer is kept for either: such a repository is asked about at every opening.
    /// </summary>
    public static bool IsLasting(string fileSystem, bool remote) =>
        !remote && (fileSystem.Equals("NTFS", StringComparison.OrdinalIgnoreCase) || fileSystem.Equals("ReFS", StringComparison.OrdinalIgnoreCase));

    /// <summary>Whether this identity lasts between openings (<see cref="IsLasting"/>), with a volume and a file ID read.</summary>
    public bool Lasting => IsLasting(FileSystem, Remote) && Volume.Length > 0 && FileId.Length > 0;

    /// <summary>The identity as the settings keep it: "NTFS 9CC676A6C6768076 0000000000000000003C0000000B00E3", with " on a share" after it for one on another computer.</summary>
    public string Text => $"{FileSystem} {Volume} {FileId}{(Remote ? " on a share" : string.Empty)}";
}
