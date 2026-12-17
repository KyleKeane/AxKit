using AxKit.Core;

namespace AxGit.Core;

/// <summary>
/// Everything axGIT remembers between runs (SPEC.md AG-8.1), in <c>%APPDATA%\AxKit\axGIT.json</c> through the bundle's
/// <see cref="SettingsFile"/>: the font, the update check and the window's place from <see cref="WindowSettings"/>,
/// plus the recent repositories. The file is plain data (bundle AX-5.6). A missing or unreadable file falls back to the
/// defaults. The repositories the user said to run git in are agreements in the bundle's consent file
/// (<see cref="GitTrust.Trusts"/>, bundle AX-11.5a); an older file's <c>trusted</c> and <c>trustedRepositories</c>
/// are passed over and never written again, and each such repository is asked about once more.
/// </summary>
public sealed class GitSettings : WindowSettings
{
    /// <summary>The repositories opened, newest first, for Repository → Open recent repository and the start without a path.</summary>
    public List<string> RecentRepositories { get; set; } = [];

    public static string DefaultPath => AppPaths.SettingsFile("axGIT");

    public static GitSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<GitSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<GitSettings>(path, change, sanitize: settings => settings.Sanitize()); // Data written, app-settings: axGIT's settings file, its recent repositories among them.

    /// <summary>Puts the repository at the front of <see cref="RecentRepositories"/>, once, and keeps the list to <see cref="RecentPaths.Max"/>.</summary>
    public void RememberRepository(string root) => RecentPaths.Remember(RecentRepositories, root, RecentPaths.Max);

    private void Sanitize()
    {
        SanitizeWindow();
        RecentRepositories = RecentPaths.Sanitize(RecentRepositories, RecentPaths.Max);
        // The answers an older file holds (its bare paths and marked trusts among them): the agreements are in the
        // consent file; what an older file holds trusts nothing.
        Retire("trusted");
        Retire("trustedRepositories");
    }
}
