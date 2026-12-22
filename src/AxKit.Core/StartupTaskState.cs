using System.Security;
using Microsoft.Win32;

namespace AxKit.Core;

/// <summary>
/// Whether Windows holds a startup task of the Store's package as on (docs/axKit/SPEC.md AX-13.4c): the state Windows'
/// Startup apps page shows and changes, which Windows keeps per user in the registry, under the package's family name
/// and the task's id (tools/make-manifest.ps1 gives each task its app's project name, "AxStart"), as the DWORD
/// <c>State</c>: 2 is on; 0 and 1 are off (1: turned off by the user). Seen on the development computer for five
/// packages of other makers, with the values 0, 1 and 2; Microsoft documents no such place. So it is read only, and only
/// ever to start more, never less: anything but a DWORD of 2 (no package, no key, no value, a value of another type, a
/// read that throws) is not on, and an app not on is started by nothing of axKit's, as before.
/// </summary>
public static class StartupTaskState
{
    /// <summary>The value of <c>State</c> that says on.</summary>
    public const int On = 2;

    /// <summary>
    /// The key under the user's registry (HKEY_CURRENT_USER) that holds every package's startup tasks, a key per package
    /// family and below it a key per task; axProcess's Startup list reads the same key (docs/axProcess/SPEC.md PR-5.9).
    /// </summary>
    public const string SystemAppData = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData";

    /// <summary>The key of a task's state under the user's registry (HKEY_CURRENT_USER).</summary>
    public static string KeyOf(string familyName, string taskId) =>
        $@"{SystemAppData}\{familyName}\{taskId}";

    /// <summary>Whether a value read from <c>State</c> says on: a DWORD (an <see cref="int"/> as .NET reads it) of 2, and nothing else.</summary>
    public static bool IsOn(object? state) => state is int value && value == On;

    /// <summary>
    /// Whether Windows holds the startup task of <paramref name="app"/> as on: false for an app without one
    /// (<see cref="App.AtSignIn"/>), outside a package, and for anything the read does not find as on.
    /// </summary>
    public static bool HoldsOn(App app)
    {
        if (!app.AtSignIn || PackageIdentity.FamilyName is not { } family)
        {
            return false;
        }

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyOf(family, app.Project));
            return IsOn(key?.GetValue("State"));
        }
        catch (Exception ex) when (ex is SecurityException or UnauthorizedAccessException or IOException or ObjectDisposedException)
        {
            Log.Info($"The state of {app.Name}'s startup task could not be read ({ex.GetType().Name}); taken as off");
            return false;
        }
    }
}
