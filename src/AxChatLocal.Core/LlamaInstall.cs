namespace AxChatLocal.Core;

/// <summary>
/// Where llama.cpp is after the page's Install llama.cpp now (SPEC.md CH-10.1; bundle AX-2.9): winget installs its
/// package <c>ggml.llamacpp</c>, a portable package of the user's scope, with every file together in a folder of
/// <c>%LOCALAPPDATA%\Microsoft\WinGet\Packages</c> named by the package's id, an underscore and winget's source
/// (<c>ggml.llamacpp_Microsoft.Winget.Source_8wekyb3d8bbwe</c> for winget's own source, winget's documented place; not
/// yet seen on a real install here). Read only, and only there: no search of the PATH or of another folder, no
/// recursion, and nothing followed out of the folder: a package folder or a server program that is a link (a reparse
/// point, by the entry's own attributes, as AxGit.Core's <c>RepositoryFiles.Reader</c> and AxTask.Core's
/// <c>Projects</c> refuse one) is passed over. The window calls it off its thread (root rule 3).
/// </summary>
public static class LlamaInstall
{
    /// <summary>The start of a package folder's name: winget's id of llama.cpp and the underscore that ends it, so that <c>ggml.llamacpp2_...</c>, another package, is not taken.</summary>
    public const string PackagePrefix = "ggml.llamacpp_";

    /// <summary>The server program's file in the package folder.</summary>
    public const string ServerFile = "llama-server.exe";

    /// <summary>The words when the program was already there and the page's field took its path (no install).</summary>
    public const string FoundWords = "llama.cpp is already on this computer. The server program's field holds its path.";

    /// <summary>The words after an install whose server program was found, its path put into the field.</summary>
    public const string InstalledWords = "The server program's field holds the path of llama.cpp's server.";

    /// <summary>The words after an install that ended well but whose server program axChatLocal did not find in winget's folder.</summary>
    public const string NotFoundWords = "axChatLocal did not find llama-server.exe where winget put llama.cpp: press Choose the server program to choose it.";

    /// <summary>winget's folder of portable packages under <paramref name="localAppData"/>.</summary>
    public static string PackagesFolder(string localAppData) => Path.Combine(localAppData, "Microsoft", "WinGet", "Packages");

    /// <summary>
    /// The whole path of <c>llama-server.exe</c> directly inside the one folder of winget's packages whose name starts
    /// with <see cref="PackagePrefix"/> and that holds it, or null: none, or more than one (two sources' packages, say),
    /// since none is better than a guess and the page's Choose the server program then chooses. A link, as the folder
    /// or the file, is passed over.
    /// </summary>
    public static string? ServerIn(string localAppData)
    {
        var found = PackageFolders(localAppData)
            .Select(folder => Path.Combine(folder, ServerFile))
            .Where(file => Attributes(file) is { } kind && !kind.HasFlag(FileAttributes.Directory) && !kind.HasFlag(FileAttributes.ReparsePoint))
            .Take(2)
            .ToList();
        return found.Count == 1 ? found[0] : null;
    }

    /// <summary>Whether winget left a package folder of llama.cpp, with or without the server in it: an install that ended well.</summary>
    public static bool PackageIn(string localAppData) => PackageFolders(localAppData).Count > 0;

    /// <summary>The package folders of llama.cpp directly in winget's folder of packages, links passed over; none when it cannot be read.</summary>
    private static List<string> PackageFolders(string localAppData)
    {
        try
        {
            return [.. Directory.EnumerateDirectories(PackagesFolder(localAppData), PackagePrefix + "*")
                .Where(folder => Path.GetFileName(folder).StartsWith(PackagePrefix, StringComparison.OrdinalIgnoreCase)
                    && Attributes(folder) is { } kind && !kind.HasFlag(FileAttributes.ReparsePoint))
                .Order(StringComparer.OrdinalIgnoreCase)];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or System.Security.SecurityException)
        {
            return [];
        }
    }

    /// <summary>An entry's own attributes (a link's, never what it points at); null when it is not there or cannot be read.</summary>
    private static FileAttributes? Attributes(string path)
    {
        try
        {
            return File.GetAttributes(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }
}
