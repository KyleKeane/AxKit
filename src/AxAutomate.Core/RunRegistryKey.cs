using AxKit.Core;
using Microsoft.Win32;

namespace AxAutomate.Core;

/// <summary>
/// The registry key a script's run may leave under the user's own hive: a stand-in of the run's own, such as the Startup
/// view's of axProcess (docs/axProcess/SPEC.md PR-5.8), at <c>HKEY_CURRENT_USER\Software\AxKit\Runs\&lt;mark&gt;</c>. A script
/// seeds it and deletes it in its last step, which a step that fails before it never reaches; the runner deletes it when
/// the script's run ends, passed or failed. Only the key of this run's own mark: never the parent key, never another
/// run's mark.
/// </summary>
public static class RunRegistryKey
{
    /// <summary>The key every run's stand-ins lie under, in the current user's hive.</summary>
    public const string Parent = @"Software\AxKit\Runs";

    /// <summary>
    /// Deletes the key of the run whose home folder is <paramref name="home"/> (its mark is <see cref="AppPaths.MarkOf"/>)
    /// under <paramref name="parent"/>, with everything under it, when it exists; returns whether it did. A parent that
    /// does not exist, or a key already gone, is no error. <paramref name="parent"/> is the real one except in a test.
    /// </summary>
    public static bool Delete(string home, string parent = Parent)
    {
        var mark = AppPaths.MarkOf(home);
        using var runs = Registry.CurrentUser.OpenSubKey(parent, writable: true);
        if (runs is null || runs.OpenSubKey(mark) is not { } found)
        {
            return false;
        }

        found.Dispose();
        runs.DeleteSubKeyTree(mark, throwOnMissingSubKey: false); // Data written, run-registry-stand-in: the run's own stand-in key deleted.
        return true;
    }
}
