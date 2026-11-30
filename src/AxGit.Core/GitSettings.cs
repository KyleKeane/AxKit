using System.Text.Json.Serialization;
using AxKit.Core;

namespace AxGit.Core;

/// <summary>
/// A repository the user said to run git in (SPEC.md AG-1.6): its root and the identity of its <c>.git</c>
/// (<see cref="FolderIdentity.Text"/>), and nothing else. <see cref="Risks"/> is read from a file written before
/// 2026-11-30, when a trust was kept with the mark of what axGIT's own reading of the repository found: such a trust
/// is read for its seal and then dropped, and the repository is asked about once more with the one question.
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
/// plus the recent repositories and those the user said to run git in, under the bundle's seal (AG-8.1a). A missing
/// or unreadable file falls back to the defaults.
/// </summary>
public sealed class GitSettings : WindowSettings
{
    /// <summary>The repositories opened, newest first, for Repository → Open recent repository and the start without a path.</summary>
    public List<string> RecentRepositories { get; set; } = [];

    /// <summary>The repositories the user said to run git in (AG-1.6), each by its root and its <c>.git</c>'s identity.</summary>
    public List<TrustedRepository> Trusted { get; set; } = [];

    /// <summary>The trusted repositories as a file written before 2026-11-16 holds them, bare paths: read for the seal, then dropped.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? TrustedRepositories { get; set; }

    /// <summary>The seal over the trusted repositories (bundle AX-5.6, AG-8.1a): written at every save, checked at every load.</summary>
    public string Seal { get; set; } = string.Empty;

    /// <summary>What the load's error text says when the seal does not check (AG-8.1a).</summary>
    public const string TrustNotUsed = "The repositories you told axGIT to run git in were changed outside axKit and are not used: axGIT asks again before it runs git in any of them.";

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

    /// <summary>
    /// The sealed fields: each answer kept as <see cref="Asked"/>, its path and its identity; a trust of an older file
    /// as it was sealed then (with its mark, and its identity after <see cref="WithIdentity"/>), so that such a file
    /// keeps its seal and loads without the error, its trusts then dropped; then the bare paths of the oldest form.
    /// </summary>
    private string SealedText() =>
        SettingsSeal.Text((Trusted ?? []).SelectMany(trusted => trusted?.Risks is null
                ? new[] { Asked, trusted?.Path, trusted?.Identity }
                : trusted.Identity is { } identity ? new[] { WithIdentity, trusted.Path, trusted.Risks, identity } : new[] { trusted.Path, trusted.Risks })
            .Concat((TrustedRepositories ?? []).SelectMany(path => new[] { path, null })));

    /// <summary>The field in front of an answer kept since 2026-11-30, in the sealed text.</summary>
    private const string Asked = "git runs in the repository";

    /// <summary>The field in front of an older trust with its git folder's identity, in the sealed text.</summary>
    private const string WithIdentity = "trusted in the git folder";

    public static GitSettings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<GitSettings>(path, out error);
        if (!SettingsSeal.Checks(path, settings.Seal, settings.SealedText(), new GitSettings().SealedText()))
        {
            settings.Trusted = [];
            settings.TrustedRepositories = null;
            error = SettingsSeal.Refused(error, TrustNotUsed);
        }

        settings.Sanitize();
        return settings;
    }

    public override void Save(string path)
    {
        Seal = SettingsSeal.Of(path, SealedText());
        // R-62: what another window saved meanwhile is kept, from a file whose seal checks, and sealed anew.
        if (SettingsFile.Save(path, this,
            file => SettingsSeal.Checks(path, file.Seal, file.SealedText(), new GitSettings().SealedText()),
            merged => merged.Seal = SettingsSeal.Of(path, merged.SealedText())))
        {
            SettingsSeal.Remember(path);
        }
    }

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
