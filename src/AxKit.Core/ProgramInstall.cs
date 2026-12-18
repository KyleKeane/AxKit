using System.Diagnostics;
using Microsoft.Win32;

namespace AxKit.Core;

/// <summary>
/// A program an app runs and Windows does not have (docs/axKit/SPEC.md AX-2.9, the user's ask of 2026-10-24): Git for
/// axTerminal's Git Bash, KeePassXC for axPass, Claude Code for axChatCloud, llama.cpp for axChatLocal. Its name, how it installs
/// (winget's package id, or its own installer's PowerShell command), and its download page for when neither can run.
/// The install is only ever started by the user, from the notice or the page that says the program is missing (bundle
/// B-15: no network call of a window's own).
/// <paramref name="InstallerArguments"/> are options of the maker's installer that winget passes on beside its own
/// silent ones (<c>--custom</c>). <paramref name="ProgramFile"/> is the file name of the program's own window, by
/// which a sign-in entry its installer added is known, and <paramref name="SignInOff"/> where the program turns that
/// off; a program without a <paramref name="ProgramFile"/> is not looked for among the sign-in entries.
/// <paramref name="AdministratorNote"/> is what the progress notice says of Windows' question where it is neither a
/// sure yes nor a sure no (<see cref="AdministratorWords"/>).
/// </summary>
public sealed record ProgramInstall(string Name, string? WingetId, string? PowerShellCommand, string Page, bool AsksForAdministrator,
    string? InstallerArguments = null, string? ProgramFile = null, string? SignInOff = null, string? AdministratorNote = null)
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static readonly ProgramInstall Git = new("Git", "Git.Git", null, "https://git-scm.com/downloads/win", AsksForAdministrator: true);

    /// <summary>PowerShell 7, for axTerminal (Windows has Windows PowerShell 5.1 only); Microsoft's own package.</summary>
    public static readonly ProgramInstall PowerShell7 = new("PowerShell 7", "Microsoft.PowerShell", null, "https://learn.microsoft.com/powershell/scripting/install/installing-powershell-on-windows", AsksForAdministrator: true);

    /// <summary>
    /// KeePassXC, of which axPass runs the command line tool only. Its installer (an MSI) by default writes a value
    /// "KeePassXC" under the user's Run key, which starts KeePassXC's window at every sign-in, and offers to start it
    /// when the installer ends: the properties AUTOSTARTPROGRAM and LAUNCHAPPONEXIT, both on by default (KeePassXC's
    /// user guide, "Installer Options", with the example <c>msiexec.exe /q /i ... AUTOSTARTPROGRAM=0</c>; its
    /// share/windows/wix-template.xml, where the Run value's component has the condition AUTOSTARTPROGRAM, which "0"
    /// empties, and the start is an event of the last page's Finish button, which a silent install never shows).
    /// Nobody who installs it for axPass asked for either (the maintainer's computer, 2026-10-21 to 2026-11-14).
    /// </summary>
    public static readonly ProgramInstall KeePassXC = new("KeePassXC", "KeePassXCTeam.KeePassXC", null, "https://keepassxc.org/download/#windows", AsksForAdministrator: true,
        InstallerArguments: "AUTOSTARTPROGRAM=0 LAUNCHAPPONEXIT=0", ProgramFile: "KeePassXC.exe",
        SignInOff: "KeePassXC, Tools, Settings, General, Automatically launch KeePassXC at system startup");

    /// <summary>Claude Code's own installer, for this user only, as its setup page gives it.</summary>
    public static readonly ProgramInstall ClaudeCode = new("Claude Code", null, "irm https://claude.ai/install.ps1 | iex", "https://code.claude.com/docs/en/setup", AsksForAdministrator: false);

    /// <summary>
    /// llama.cpp, whose server axChatLocal starts (docs/axChatLocal/SPEC.md CH-10.1): winget's package of the maker's own
    /// release, a portable package of the user's scope, which needs no administrator. It depends on Microsoft's Visual
    /// C++ runtime (<c>Microsoft.VCRedist.2015+.x64</c>), which winget installs with it when it is missing, and Windows
    /// then asks for an administrator's yes: so <see cref="AsksForAdministrator"/> (the failure's words name a No) and
    /// its own sentence for the progress notice. The files sit together in winget's folder of packages, where
    /// AxChatLocal.Core's <c>LlamaInstall</c> finds the server.
    /// </summary>
    public static readonly ProgramInstall LlamaCpp = new("llama.cpp", "ggml.llamacpp", null, "https://github.com/ggml-org/llama.cpp/releases", AsksForAdministrator: true,
        ProgramFile: "llama-server.exe",
        AdministratorNote: "It installs for your account only. Windows asks for an administrator's yes only when Microsoft's Visual C++ runtime, which llama.cpp needs, is not yet on this computer: then choose Yes. ");

    /// <summary>
    /// What the progress notice says first of Windows' question: the program's own note where it has one; else that
    /// Windows will ask and to choose Yes, or that it installs for this account and Windows asks nothing.
    /// </summary>
    public string AdministratorWords => AdministratorNote
        ?? (AsksForAdministrator
            ? "Windows will ask whether the installer may make changes to this computer: choose Yes. "
            : "It installs for your account only; Windows asks nothing. ");

    /// <summary>
    /// What a window says, and the log holds as an error, when Install it now is pressed under the run's guard
    /// (<see cref="RefusedInRun(string?)"/>). It names the variable, so that a window of the user's own that carries it by
    /// accident says what to take away; it is one of <see cref="AutomationEnvironment.GuardRefusals"/>.
    /// </summary>
    public const string NotInRun = $"Nothing was installed: the variable {AutomationEnvironment.NoRealClaudeVariable} is set for this window, as in a test run that is not live, and such a window runs no installer.";

    /// <summary>What a window says, and the log holds as an error, when the install of an update is asked for under the run's guard (AX-3, <c>UpdateFlow</c>); one of <see cref="AutomationEnvironment.GuardRefusals"/>.</summary>
    public const string UpdateNotInstalledInRun = $"No update was installed: the variable {AutomationEnvironment.NoRealClaudeVariable} is set for this window, as in a test run that is not live, and such a window runs no installer.";

    /// <summary>What a window says, and the log holds as an error, when Check for updates is chosen under the run's guard (AX-3, <c>UpdateFlow</c>): the check asks GitHub, which no such run may; one of <see cref="AutomationEnvironment.GuardRefusals"/>.</summary>
    public const string UpdateNotCheckedInRun = $"No update check was made: the variable {AutomationEnvironment.NoRealClaudeVariable} is set for this window, as in a test run that is not live, and such a window does not check for updates.";

    // Security rule SR-69: In a test run that is not live.
    /// <summary>
    /// Whether an install, or a check for updates, is refused under a run's guard: <paramref name="standInFolder"/> is
    /// the variable <see cref="AutomationEnvironment.NoRealClaudeVariable"/>, which a run of the window scripts that is
    /// not live gives every process it starts, and under which Claude Code's launcher starts only the run's stand-ins
    /// (<see cref="ClaudeCodeProgram.LineFor(string, IEnumerable{string}, string?)"/>). While it is set, Install it now
    /// runs no installer and the window neither checks for updates nor installs one: an installer downloads from the
    /// network and changes the computer, and the check asks GitHub, which no such run may do. Null or empty, no guard.
    /// </summary>
    public static bool RefusedInRun(string? standInFolder) => !string.IsNullOrEmpty(standInFolder);

    /// <summary><see cref="RefusedInRun(string?)"/> of this process's own environment.</summary>
    public static bool RefusedInRun() => RefusedInRun(Environment.GetEnvironmentVariable(AutomationEnvironment.NoRealClaudeVariable));

    /// <summary>
    /// winget, Windows' package manager (the App Installer), where Windows puts it for the user; null on a Windows
    /// without it. Never a winget.exe found on the PATH, which any folder there could hold (security rule SR-48).
    /// </summary>
    private static string? Winget()
    {
        // Security rule SR-48: A program axKit installs comes from Windows' own winget.
        var apps = Path.Combine(SystemPrograms.WindowsApps, "winget.exe");
        return File.Exists(apps) ? apps : null;
    }

    /// <summary>The process that installs it, without a window; null when it cannot be installed from here.</summary>
    public ProcessStartInfo? StartInfo()
    {
        ProcessStartInfo info;
        if (PowerShellCommand is { } command)
        {
            info = new ProcessStartInfo(SystemPrograms.PowerShell);
            foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", command })
            {
                info.ArgumentList.Add(argument);
            }
        }
        else if (WingetId is { } id && Winget() is { } winget)
        {
            info = new ProcessStartInfo(winget);
            foreach (var argument in WingetArguments(id, InstallerArguments))
            {
                info.ArgumentList.Add(argument);
            }
        }
        else
        {
            return null;
        }

        info.UseShellExecute = false;
        // The installer starts in the system's folder, never in the folder the window holds: a downloaded folder's
        // files are not on the way of a program an installer looks for by name.
        info.WorkingDirectory = Environment.SystemDirectory;
        info.CreateNoWindow = true;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        return info;
    }

    /// <summary>
    /// winget's arguments: the package by its exact id from winget's own source (security rule SR-48: never another source the user
    /// added), every question answered, the installer silent. <paramref name="installerArguments"/>, when given, go to
    /// the maker's installer in addition to winget's silent ones (<c>--custom</c>, "Arguments to be passed on to the
    /// installer in addition to the defaults"; never <c>--override</c>, which would replace the silent ones).
    /// </summary>
    public static IReadOnlyList<string> WingetArguments(string id, string? installerArguments = null)
    {
        // Security rule SR-48: A program axKit installs comes from Windows' own winget.
        List<string> arguments = ["install", "--id", id, "--exact", "--source", "winget", "--silent", "--accept-package-agreements", "--accept-source-agreements", "--disable-interactivity"];
        if (installerArguments is not null)
        {
            arguments.Add("--custom");
            arguments.Add(installerArguments);
        }

        return arguments;
    }

    /// <summary>
    /// The user's sign-in entries, the values of Windows' Run key of the user by name; empty when the key cannot be
    /// read. Read before and after an install, for <see cref="AddedSignInEntry"/>; nothing here writes the key.
    /// </summary>
    public static IReadOnlyDictionary<string, string> SignInEntries()
    {
        var entries = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            if (key is null)
            {
                return entries;
            }

            foreach (var name in key.GetValueNames())
            {
                entries[name] = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames)?.ToString() ?? string.Empty;
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
        {
            Log.Error("The sign-in entries could not be read", ex);
        }

        return entries;
    }

    /// <summary>
    /// The name of the sign-in entry an install added for a program: a value that was not there
    /// <paramref name="before"/>, is there <paramref name="after"/>, and whose command names
    /// <paramref name="programFile"/> ("KeePassXC.exe", whatever the case); null when there is none. An entry that was
    /// there before is the user's own and is never reported.
    /// </summary>
    public static string? AddedSignInEntry(IReadOnlyDictionary<string, string> before, IReadOnlyDictionary<string, string> after, string programFile)
    {
        foreach (var (name, command) in after)
        {
            if (!before.Keys.Contains(name, StringComparer.OrdinalIgnoreCase) && command.Contains(programFile, StringComparison.OrdinalIgnoreCase))
            {
                return name;
            }
        }

        return null;
    }

    /// <summary>
    /// What the window says when the installer left the program starting at sign-in: that it did, that the app does not
    /// need it, and where it is turned off. The entry stays: it is the user's and the program's setting, not axKit's.
    /// </summary>
    public string SignInNotice(string appName) =>
        $"{Name}'s installer set it to start with Windows. {appName} does not need that. To turn it off: {SignInOff ?? "Windows' Settings, Apps, Startup"}.";

    /// <summary>
    /// The process's PATH made again from Windows' own (the machine's, then the user's), so that a program installed
    /// while the window runs is found without starting it again; the other variables stay as they are.
    /// </summary>
    public static void RefreshPath() =>
        Environment.SetEnvironmentVariable("PATH", CombinePath(
            Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Machine),
            Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User),
            Environment.GetEnvironmentVariable("PATH")));

    /// <summary>The machine's PATH, the user's, then any of the process's own entries neither holds, each once.</summary>
    public static string CombinePath(string? machine, string? user, string? current)
    {
        var entries = new List<string>();
        foreach (var part in $"{machine};{user};{current}".Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var expanded = Environment.ExpandEnvironmentVariables(part);
            if (!entries.Contains(expanded, StringComparer.OrdinalIgnoreCase))
            {
                entries.Add(expanded);
            }
        }

        return string.Join(';', entries);
    }
}
