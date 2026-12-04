using System.Runtime.CompilerServices;
using AxKit.Core;

namespace AxKit.TestShared;

/// <summary>
/// The places axKit Tools' path rules ask about (<see cref="ToolPaths.Folders"/>: the settings folder, where AI help's
/// and axClaude's files name the folders Claude Code works in, and the local folder) are folders of the test process's
/// own under the temporary path, never the user's (the second look at c48220bd, M1 point 5: a probe read the real
/// ai-help.json through the path rules' check, now <see cref="ToolPaths.Judge"/>). Set as the test assembly loads, before any test can ask, as
/// <see cref="TestLog"/> does for the log; compiled into every test project through tests/Directory.Build.props.
/// <c>ToolPathsTests</c> holds it.
/// </summary>
internal static class TestToolPaths
{
    /// <summary>The folder of this test process's places: nothing is made in it until a test writes a file there.</summary>
    public static string Folder { get; } = Path.Combine(Path.GetTempPath(), "axkit-test-toolpaths", Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));

#pragma warning disable CA2255 // A module initializer in a test assembly is meant: it runs before any test.
    [ModuleInitializer]
    internal static void UseTestFolders()
    {
        ToolPaths.Folders = new ToolPaths.Places(Path.Combine(Folder, "settings"), Path.Combine(Folder, "local"), () => Path.Combine(Folder, "Claude"));
        // The folder goes with the test process (the look at 6da8155d): nothing of a run is left under the temporary path.
        AppDomain.CurrentDomain.ProcessExit += (_, _) => RemoveFolder();
    }
#pragma warning restore CA2255

    /// <summary>The test process's folder removed, whatever a test left in it; a junction inside is removed as a link, never followed.</summary>
    private static void RemoveFolder()
    {
        try
        {
            if (Directory.Exists(Folder))
            {
                Directory.Delete(Folder, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A file still held by a test's last moment: left for the next run's temporary-folder cleanup.
        }
    }
}
