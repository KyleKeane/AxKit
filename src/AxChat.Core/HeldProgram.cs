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

    /// <summary>The words of a start refused because a library in the program's folder is a program library for another kind of processor than the program's (the last look at C3c, L3).</summary>
    public const string OtherMachineWords = "A library in the server program's folder is built for another kind of processor than the program, so it is no part of this build: remove it from the folder";

    /// <summary>Whether words are one of the refusals <see cref="Hold"/> throws as an <see cref="InvalidOperationException"/>.</summary>
    public static bool IsRefusal(string words) => words is NotInFolderWords or OtherMachineWords;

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
            var machine = MachineOf(file);
            foreach (var name in LibrariesIn(folder))
            {
                var library = ProgramFile.Hold(ProgramFile.StartPath(folder + "\\" + name));
                held.Add(library);
                if (ProgramFile.NtPath(library.SafeFileHandle) is not { } path || !string.Equals(path, folder + "\\" + name, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(NotInFolderWords);
                }

                // L3: a native library of another processor's than the program is no part of its build.
                if (machine is { } programMachine && MachineOf(library) is { } libraryMachine && libraryMachine != programMachine && !IsManaged(library))
                {
                    throw new InvalidOperationException(OtherMachineWords);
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

    /// <summary>
    /// The processor a program file is built for (the PE header's <c>Machine</c>, read through the held handle): 0x8664
    /// for x64, 0x14C for x86, 0xAA64 for ARM64; null for a file that is no program file. Pure but for the read.
    /// </summary>
    public static ushort? MachineOf(FileStream file) => Header(file) is { } header ? header.Machine : null;

    /// <summary>Whether a program file is a .NET assembly (its CLR header present), which Windows' loader never loads as a native library, whatever its machine.</summary>
    public static bool IsManaged(FileStream file) => Header(file) is { Managed: true };

    /// <summary>The PE header's machine and whether the file has a CLR header; null for no program file.</summary>
    private static (ushort Machine, bool Managed)? Header(FileStream file)
    {
        var head = new byte[4096];
        var read = RandomAccess.Read(file.SafeFileHandle, head, 0);
        if (read < 0x40 || head[0] != (byte)'M' || head[1] != (byte)'Z')
        {
            return null;
        }

        var pe = BitConverter.ToInt32(head, 0x3C);
        if (pe < 0 || pe + 24 + 2 > read || head[pe] != (byte)'P' || head[pe + 1] != (byte)'E' || head[pe + 2] != 0 || head[pe + 3] != 0)
        {
            return null;
        }

        var machine = BitConverter.ToUInt16(head, pe + 4);
        var optional = pe + 24;
        var magic = BitConverter.ToUInt16(head, optional);
        // The CLR runtime header is the 15th data directory: after 96 bytes of a PE32 optional header, 112 of a PE32+.
        var directories = optional + (magic == 0x20B ? 112 : 96);
        var clr = directories + (14 * 8);
        var managed = clr + 8 <= read && BitConverter.ToUInt32(head, clr) != 0;
        return (machine, managed);
    }

    /// <summary>The libraries of a native folder: every file whose name ends in <c>.dll</c>, in any case, sorted by name.</summary>
    private static IReadOnlyList<string> LibrariesIn(string ntFolder) =>
        Directory.EnumerateFiles(ProgramFile.StartPath(ntFolder))
            .Select(path => path[(path.LastIndexOf('\\') + 1)..])
            .Where(name => name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
}
