namespace AxKit.Core;

/// <summary>
/// The mutex of a file that several windows read, change and write (docs/axKit/SPEC.md AX-5.7):
/// its name, the same for every process that writes that file, and the wait for it. For the settings files
/// (<see cref="SettingsFile"/>), the recently closed list (<see cref="RecentlyClosed"/>) among them: each change of
/// a settings file (<see cref="SettingsFile.Change{T}"/>) reads the file, makes its one change and writes it under
/// the mutex, so that two windows changing it in the same instant never write over each other's change.
/// </summary>
public static class FileMutex
{
    /// <summary>The name of the mutex of <paramref name="file"/>: <paramref name="kind"/> and a hash of the file's full path, whatever its case.</summary>
    public static string Name(string kind, string file)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Path.GetFullPath(file).ToLowerInvariant()));
        return kind + Convert.ToHexString(hash, 0, 16);
    }

    /// <summary>Whether this thread now holds the mutex, after waiting at most <paramref name="waitMilliseconds"/>; one a process ended while holding is held too.</summary>
    public static bool Held(Mutex mutex, int waitMilliseconds)
    {
        try
        {
            return mutex.WaitOne(waitMilliseconds);
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }
}
