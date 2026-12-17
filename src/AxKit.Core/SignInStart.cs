using System.Diagnostics;
using Microsoft.Win32;

namespace AxKit.Core;

/// <summary>
/// Start with Windows for a background app (docs/axStart/SPEC.md AS-1.3; axStart and axClip): a value under the
/// user's Run key, "AxKit axStart" with <c>"…\AxKit.exe" start --hidden</c>, made or removed when the app's setting
/// flips and checked at each start. Only the installed program writes it, naming
/// itself: a development build never puts itself, or an older installed copy, into the sign-in. The Store's copy
/// writes nothing (docs/axKit/SPEC.md AX-13.4): its package declares a startup task per app, which Windows lists under
/// Settings, Apps, Startup, where the user turns it on or off; <see cref="OpenWindowsStartupSettings"/> opens that page.
/// </summary>
public static class SignInStart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>The value's name for an app: "AxKit axStart".</summary>
    private static string ValueName(string appName) => "AxKit " + appName;

    /// <summary>
    /// Whether this process touches the Run key at all: never the Store's copy, whose package starts it, and never a
    /// window of a test run, whose settings are its own while the Run key is the user's (a run's window with the
    /// setting off would otherwise take the user's own "AxKit axStart" value away).
    /// </summary>
    public static bool Applies(bool packaged, bool testRun) => !packaged && !testRun;

    /// <summary>
    /// Whether a start writes the Run key from the setting it loaded (<see cref="ApplyAtStart"/>): as <see cref="Applies"/>,
    /// and only after a load that read the setting itself (<see cref="SettingsFile.ValueRead"/>; AX-5.3): a load that
    /// could not read the file, or read it but not <c>startWithWindows</c>, holds the default, on, and would put back a
    /// value the user had turned off; the first start whose load reads the setting applies it as it is. Another value
    /// that did not read does not hold it: the setting that read is the user's own.
    /// </summary>
    public static bool AppliesAtStart(bool packaged, bool testRun, string? loadError) =>
        Applies(packaged, testRun) && SettingsFile.ValueRead(loadError, HotkeySettings.StartWithWindowsMember);

    /// <summary>The value as the loaded setting says, at an app's start (AS-1.3), unless <see cref="AppliesAtStart"/> says no.</summary>
    public static void ApplyAtStart(string appName, string verb, bool on, string? loadError)
    {
        // A window opened in a run through axKit Tools leaves the Run key as it is, quietly: the next start of the user's own applies it.
        if (AppliesAtStart(PackageIdentity.IsPackaged, AutomationEnvironment.Requested, loadError) && ToolScope.State == ToolRunState.Outside)
        {
            Apply(appName, verb, on);
        }
    }

    /// <summary>The value as the setting says: written when on and AxKit is installed, removed when off; nothing in the Store's copy or in a test run (<see cref="Applies"/>).</summary>
    public static void Apply(string appName, string verb, bool on)
    {
        // Start with Windows is a setting: never changed through axKit Tools, allowed or not (ToolDoor).
        if (!Applies(PackageIdentity.IsPackaged, AutomationEnvironment.Requested) || ToolDoor.SettingsCheck() is not null)
        {
            return;
        }

        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey); // Data written, sign-in-start: the Run key's value of this app.
            if (on && IsInstalledProgram())
            {
                key.SetValue(ValueName(appName), $"\"{AppPaths.InstalledExe}\" {verb} --hidden"); // Data written, sign-in-start: the Run key's value of this app.
            }
            else if (!on)
            {
                key.DeleteValue(ValueName(appName), throwOnMissingValue: false); // Data written, sign-in-start: the Run key's value of this app.
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            Log.Error("The sign-in start could not be changed", ex);
        }
    }

    /// <summary>
    /// Whether an app's settings file says that its Start with Windows is off: the JSON text holds
    /// <c>"startWithWindows": false</c>. No text, a text that is not JSON, and a file without the value are not off:
    /// the setting is on at first. For a background app without a startup task of its own in the Store's copy, which
    /// is started with the others there and has only its own setting to say no (<see cref="StoreFirstStart"/>).
    /// </summary>
    public static bool TurnedOff(string? settingsText)
    {
        if (string.IsNullOrWhiteSpace(settingsText))
        {
            return false;
        }

        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(settingsText, new System.Text.Json.JsonDocumentOptions { CommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true });
            return document.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object
                && document.RootElement.EnumerateObject().Any(member =>
                    string.Equals(member.Name, "startWithWindows", StringComparison.OrdinalIgnoreCase) && member.Value.ValueKind == System.Text.Json.JsonValueKind.False);
        }
        catch (System.Text.Json.JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Windows' Startup apps page (Settings, Apps, Startup), where the Store's copy's sign-in start is turned on or off
    /// (AX-13.4). False when Windows could not open it.
    /// </summary>
    public static bool OpenWindowsStartupSettings()
    {
        // The page of a setting: never opened through axKit Tools, allowed or not (ToolDoor).
        if (ToolDoor.SettingsCheck() is not null)
        {
            return false;
        }

        try
        {
            // Outside call, program, Windows: opens Windows' Startup apps page in the Settings app through the Windows
            // shell (the ms-settings: address), from the Store's copy's Start with Windows item (AX-13.4).
            Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Log.Error("Windows' Startup apps page could not be opened", ex);
            return false;
        }
    }

    /// <summary>
    /// Whether this process is the installed program: only then is the value written, since an installed copy older
    /// than the app would take its verb for a path and greet every sign-in with an error.
    /// </summary>
    private static bool IsInstalledProgram() =>
        Environment.ProcessPath is { } path && string.Equals(Path.GetFullPath(path), Path.GetFullPath(AppPaths.InstalledExe), StringComparison.OrdinalIgnoreCase);
}
