using System.Text.Json.Serialization;
using AxKit.Core;

namespace AxGit.Core;

/// <summary>
/// A repository the user said to run git in (SPEC.md AG-1.6): its root and the identity of its <c>.git</c>
/// (<see cref="FolderIdentity.Text"/>), and nothing else. <see cref="Risks"/> is read from a file written before
/// 2026-11-30, when a trust was kept with the mark of what axGIT's own reading of the repository found: such a trust
/// is read and then dropped, and the repository is asked about once more with the one question.
/// </summary>
public sealed record TrustedRepository(string Path, string? Identity = null)
{
    /// <summary>The mark of an older file's trust; null for every answer kept since 2026-11-30, and never written.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Risks { get; init; }
}

/// <summary>
/// Everything axGIT remembers between runs (SPEC.md AG-8.1), in <c>%APPDATA%\AxKit\axGIT.json</c> through the bundle's
/// <see cref="SettingsFile"/>: the font, the update check and the window's place from <see cref="WindowSettings"/>,
/// plus the recent repositories and those the user said to run git in. The file is plain data (bundle AX-5.6): a
/// repository it names with its identity is not asked about again. A missing or unreadable file falls back to the
/// defaults.
/// </summary>
public sealed class GitSettings : WindowSettings
{
    /// <summary>The repositories opened, newest first, for Repository → Open recent repository and the start without a path.</summary>
    public List<string> RecentRepositories { get; set; } = [];

    /// <summary>The repositories the user said to run git in (AG-1.6), each by its root and its <c>.git</c>'s identity.</summary>
    public List<TrustedRepository> Trusted { get; set; } = [];

    /// <summary>The trusted repositories as a file written before 2026-11-16 holds them, bare paths: read, then dropped.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? TrustedRepositories { get; set; }

    public static string DefaultPath => AppPaths.SettingsFile("axGIT");

    /// <summary>
    /// Whether the user said to run git in the repository at <paramref name="root"/> whose <c>.git</c> is
    /// <paramref name="identity"/> (AG-1.6): the same path and the same lasting identity. Another repository at the
    /// same path (a clone made again) is asked about as a new one, and one whose identity does not last (a share, a FAT
    /// drive, <see cref="FolderIdentity.Lasting"/>) at every opening.
    /// </summary>
    public bool Trusts(string root, FolderIdentity? identity) =>
        identity is { Lasting: true } && Find(root) is { Risks: null } trusted && trusted.Identity == identity.Text;

    /// <summary>The answer kept for the repository; false when it is kept so already, and when its identity does not last, where nothing is kept.</summary>
    public bool Trust(string root, FolderIdentity? identity)
    {
        if (identity is not { Lasting: true })
        {
            return false;
        }

        var entry = new TrustedRepository(root, identity.Text);
        if (Find(root) == entry)
        {
            return false;
        }

        Trusted.RemoveAll(trusted => string.Equals(trusted.Path, root, StringComparison.OrdinalIgnoreCase));
        Trusted.Add(entry);
        return true;
    }

    private TrustedRepository? Find(string root) =>
        Trusted.FirstOrDefault(trusted => string.Equals(trusted.Path, root, StringComparison.OrdinalIgnoreCase));

    public static GitSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<GitSettings>(path, out error);
        settings.Sanitize();
        return settings;
    }

    /// <summary>The settings written; what another window saved meanwhile is kept (R-62).</summary>
    public override void Save(string path) => SettingsFile.Save(path, this);

    /// <summary>Puts the repository at the front of <see cref="RecentRepositories"/>, once, and keeps the list to <see cref="RecentPaths.Max"/>.</summary>
    public void RememberRepository(string root) => RecentPaths.Remember(RecentRepositories, root, RecentPaths.Max);

    private void Sanitize()
    {
        SanitizeWindow();
        RecentRepositories = RecentPaths.Sanitize(RecentRepositories, RecentPaths.Max);
        // An older file's trusts were for the mark of a reading axGIT no longer makes: dropped, and asked about once more.
        var all = (Trusted ?? []).Where(trusted => trusted is { Risks: null, Identity.Length: > 0 } && !string.IsNullOrWhiteSpace(trusted.Path));
        Trusted = [];
        foreach (var trusted in all)
        {
            if (Find(trusted.Path) is null)
            {
                Trusted.Add(trusted);
            }
        }

        TrustedRepositories = null;
    }
}
