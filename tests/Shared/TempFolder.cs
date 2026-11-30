namespace AxKit.TestShared;

/// <summary>
/// A fresh folder under the temporary path for one test or one test class ("axkit-test-&lt;run&gt;-&lt;prefix&gt;-&lt;guid&gt;"),
/// made at once and deleted with everything in it on Dispose. Compiled into every test project through
/// tests/Directory.Build.props. Every such folder starts with <see cref="Mark"/>, which is in test.ps1's table of
/// the tests' own folders (the review's third pass of 2026-11-27, L7), and then the run's own mark
/// (<see cref="Run"/>, the fourth pass, L4): test.ps1 counts the folders of its own run after it, so that another
/// run beside it (the push check on a clean copy) never makes a clean run fail.
/// </summary>
internal sealed class TempFolder : IDisposable
{
    /// <summary>What the name of every test's temporary folder starts with.</summary>
    public const string Mark = "axkit-test-";

    /// <summary>
    /// The run's own mark with a hyphen after it, from the variable test.ps1 sets for its run (<c>AXKIT_TEST_RUN</c>);
    /// empty for a run without it. Every folder a test makes in the temporary folder has it right after its
    /// table's beginning (TempFolderTests holds that).
    /// </summary>
    public static string Run { get; } = Environment.GetEnvironmentVariable("AXKIT_TEST_RUN") is { Length: > 0 } run ? run + "-" : string.Empty;

    /// <summary>
    /// The folder is made under the temporary path's long names (GetFullPath undoes a short name with a tilde, which the
    /// TEMP of a build computer can hold for its account's folder): axGIT reads a path only under the names it really
    /// has (its review's eleventh pass, H1), and the tests write these paths into settings.
    /// </summary>
    public TempFolder(string prefix)
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetFullPath(System.IO.Path.GetTempPath()), Mark + Run + prefix + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    /// <summary>The folder's full path.</summary>
    public string Path { get; }

    /// <summary>Writes the bytes to the file of that name in the folder (a name with folders in it makes them) and returns its path.</summary>
    public string File(string name, byte[] bytes)
    {
        var path = Prepare(name);
        System.IO.File.WriteAllBytes(path, bytes);
        return path;
    }

    /// <summary>Writes the text, as UTF-8 without a byte order mark, to the file of that name in the folder and returns its path.</summary>
    public string File(string name, string text)
    {
        var path = Prepare(name);
        System.IO.File.WriteAllText(path, text);
        return path;
    }

    /// <summary>
    /// The folder deleted with everything in it. A read-only file stops a delete, and git writes every object so:
    /// the mark is taken off every file. A program a test started can hold the folder for a moment after it ended
    /// (the review's third pass of 2026-11-27, L7: 1,027 folders of axkit-approval-scripts and 3 of axmcp-stdio
    /// were left in the temporary folder, each over a git repository or a server's working folder), so the delete
    /// is tried again for up to two seconds. What is still left then shows in test.ps1's count of the tests' own
    /// folders, which must not grow over a run.
    /// </summary>
    public void Dispose()
    {
        for (var tries = 0; tries < 20 && Directory.Exists(Path); tries++)
        {
            try
            {
                foreach (var file in Directory.EnumerateFiles(Path, "*", SearchOption.AllDirectories))
                {
                    System.IO.File.SetAttributes(file, FileAttributes.Normal);
                }

                Directory.Delete(Path, recursive: true);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(100);
            }
        }
    }

    private string Prepare(string name)
    {
        var path = System.IO.Path.Combine(Path, name);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        return path;
    }
}
