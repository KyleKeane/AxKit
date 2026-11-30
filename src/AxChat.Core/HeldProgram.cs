namespace AxChat.Core;

/// <summary>
/// The server's code, held (SPEC.md CH-10.6; docs/axChat/local-system.md section 6; the third look at C3, H-d): the
/// program and every library in its folder (each file whose name ends in <c>.dll</c>), each opened for reading with
/// others allowed to read it alone (<see cref="ProgramFile.Hold"/>) and its SHA-256 taken through that handle, from the
/// hash to the server's end: no program writes, renames, replaces or removes one of them, nor renames the folder,
/// while it is held. The libraries are opened by the program's own native folder under Windows' global root, and each
/// is checked to be a file of that folder by its own native path (a link to a file elsewhere is refused, since the link
/// itself could be turned). What it cannot hold off is a file added to the folder: the start compares the folder's
/// libraries again just before the server runs, and the watchdog at each check (<see cref="LibrariesNow"/>).
/// </summary>
public sealed class HeldProgram : IDisposable
{
    /// <summary>The words of a start refused because a file of the server's code could not be read.</summary>
    public const string UnreadableWords = "The server program or a library in its folder could not be read, so axChat cannot check that they are the ones you approved";

    /// <summary>The words of a start refused because a library in the program's folder leads to a file elsewhere (a link).</summary>
    public const string NotInFolderWords = "A library in the server program's folder is a link to a file elsewhere, so axChat cannot hold it unchanged";

    private readonly List<FileStream> _held;

    private HeldProgram(List<FileStream> held, string ntPath, FileIdentity identity, IReadOnlyList<ServerFile> files)
    {
        _held = held;
        NtPath = ntPath;
        Identity = identity;
        Files = files;
    }

    /// <summary>The program's native path (<see cref="ProgramFile.NtPath"/>), which every process of the server is created from.</summary>
    public string NtPath { get; }

    /// <summary>The program's identity, the second condition at a start (<see cref="ProgramFile.IdentityOfImage"/>).</summary>
    public FileIdentity Identity { get; }

    /// <summary>The files as held and hashed: the program first, then the libraries by name.</summary>
    public IReadOnlyList<ServerFile> Files { get; }

    /// <summary>The path the server is started from: the program's native path under Windows' global root.</summary>
    public string StartPath => ProgramFile.StartPath(NtPath);

    /// <summary>The names of the libraries held, in any case.</summary>
    public IReadOnlySet<string> Libraries => Files.Skip(1).Select(file => file.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The program <paramref name="program"/> and every library in its folder, held and hashed. Throws
    /// <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/> when a file cannot be opened or read
    /// (<see cref="UnreadableWords"/>), and <see cref="InvalidOperationException"/> with <see cref="NotInFolderWords"/> for
    /// a library that is a file elsewhere; nothing stays held then.
    /// </summary>
    public static HeldProgram Hold(string program)
    {
        var held = new List<FileStream>();
        try
        {
            var file = ProgramFile.Hold(program);
            held.Add(file);
            var ntPath = ProgramFile.NtPath(file.SafeFileHandle) ?? throw new IOException("no native path");
            var identity = ProgramFile.IdentityOf(file.SafeFileHandle) ?? throw new IOException("no identity");
            var folder = ProgramFile.StartFolder(ntPath);
            var files = new List<ServerFile> { new(ntPath[(folder.Length + 1)..], ProgramApproval.Of(file)) };
            foreach (var name in LibrariesIn(folder))
            {
                var library = ProgramFile.Hold(ProgramFile.StartPath(folder + "\\" + name));
                held.Add(library);
                if (ProgramFile.NtPath(library.SafeFileHandle) is not { } path || !string.Equals(path, folder + "\\" + name, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(NotInFolderWords);
                }

                files.Add(new ServerFile(name, ProgramApproval.Of(library)));
            }

            return new HeldProgram(held, ntPath, identity, files);
        }
        catch
        {
            foreach (var file in held)
            {
                file.Dispose();
            }

            throw;
        }
    }

    /// <summary>The names of the libraries in the program's folder now, by name in any case; throws as <see cref="Directory.EnumerateFiles(string)"/> does.</summary>
    public IReadOnlyList<string> LibrariesNow() => LibrariesIn(ProgramFile.StartFolder(NtPath));

    /// <summary>Lets every file go.</summary>
    public void Dispose()
    {
        foreach (var file in _held)
        {
            file.Dispose();
        }
    }

    /// <summary>The libraries of a native folder: every file whose name ends in <c>.dll</c>, in any case, sorted by name.</summary>
    private static IReadOnlyList<string> LibrariesIn(string ntFolder) =>
        Directory.EnumerateFiles(ProgramFile.StartPath(ntFolder))
            .Select(path => path[(path.LastIndexOf('\\') + 1)..])
            .Where(name => name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
}
