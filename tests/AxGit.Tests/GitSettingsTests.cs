using AxGit.Core;
using AxKit.Core;

namespace AxGit.Tests;

/// <summary>
/// The repositories the user said to run git in, and what each answer is kept with (SPEC.md AG-1.6, AG-8.1): since
/// 2026-12-02 an agreement in the bundle's consent file (bundle AX-11.5a, <see cref="GitTrust.Trusts"/>), for the
/// repository's path with its .git's identity (<see cref="FolderIdentity"/>) as the mark; another .git at the same path
/// is asked about as a new one; an older axGIT.json's answers trust nothing; and the settings file is plain data
/// (bundle AX-5.6). Identities made up stand for the real ones.
/// </summary>
public sealed class GitSettingsTests
{
    /// <summary>A .git on NTFS, whose identity lasts.</summary>
    private static readonly FolderIdentity Folder = new("NTFS", "9CC676A6C6768076", "0000000000000000003C0000000B00E3");

    private static readonly DateTime When = new(2026, 12, 2);

    [Fact]
    public void A_settings_file_loads_as_it_was_saved()
    {
        using var temp = new TempFolder("axgit-settings");
        var path = Path.Combine(temp.Path, "axGIT.json");
        var settings = new GitSettings { FontSize = 14 };
        settings.RememberRepository(@"C:\repo");
        SettingsText.Write(path, settings);
        Assert.DoesNotContain("trusted", File.ReadAllText(path), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("seal", File.ReadAllText(path));

        var loaded = GitSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal(14, loaded.FontSize);
        Assert.Equal([@"C:\repo"], loaded.RecentRepositories);
    }

    /// <summary>An answer written is found by a second reader of the consent file at once, for the .git it names alone; one taken back there is not.</summary>
    [Fact]
    public void An_answer_kept_is_found_by_a_second_reader_at_once_and_one_taken_back_is_not()
    {
        using var temp = new TempFolder("axgit-settings");
        var consent = Path.Combine(temp.Path, "consent.json");
        Assert.False(GitTrust.Trusts(consent, @"C:\repo", Folder));
        Assert.True(GitTrust.Keep(consent, @"C:\repo", Folder, "6.0.0", When));
        Assert.True(GitTrust.Trusts(consent, @"c:\REPO\", Folder));
        Assert.True(GitTrust.Keep(consent, @"C:\other", Folder with { FileId = "2" }, "6.0.0", When));
        Assert.True(GitTrust.Trusts(consent, @"C:\other", Folder with { FileId = "2" }));
        Assert.True(GitTrust.Trusts(consent, @"C:\repo", Folder));
        Assert.Equal("axGIT, Git in the repository C:\\repo, 2 December 2026, axKit 6.0.0", Consent.Line(Consent.Read(consent)[0]));

        // The first connection's agreement beside them is another one, and trusts no repository.
        Assert.True(Consent.Record(consent, GitTrust.ConsentApp, ConsentTarget.Git.Program, "6.0.0", When));
        Assert.True(Consent.Withdraw(consent, GitTrust.ConsentApp, GitTrust.ConsentTargetOf(@"C:\repo")));
        Assert.False(GitTrust.Trusts(consent, @"C:\repo", Folder));
        Assert.True(GitTrust.Trusts(consent, @"C:\other", Folder with { FileId = "2" }));
        Assert.True(Consent.Given(consent, "axGIT", "Git"));
    }

    /// <summary>
    /// An answer is for the .git it was given for: another one at the same path (a clone made again) is asked about;
    /// a volume whose identities do not last (FAT, exFAT, a share, whatever file system it reports) keeps no answer,
    /// and such a repository is asked about at every opening. Decided from the identities: no such volume here.
    /// </summary>
    [Fact]
    public void An_answer_holds_only_for_the_git_folder_it_was_given_for()
    {
        using var temp = new TempFolder("axgit-settings");
        var consent = Path.Combine(temp.Path, "consent.json");
        Assert.True(GitTrust.Keep(consent, @"C:\repo", Folder, "6.0.0", When));
        Assert.False(GitTrust.Trusts(consent, @"C:\repo", Folder with { FileId = "0000000000000000003C0000000B00E4" }));
        Assert.False(GitTrust.Trusts(consent, @"C:\repo", null));
        Assert.False(GitTrust.Trusts(consent, @"C:\elsewhere", Folder));

        // Answered again for the new one: one agreement, for it.
        Assert.True(GitTrust.Keep(consent, @"C:\repo", Folder with { FileId = "5" }, "6.0.0", When));
        Assert.Single(Consent.Read(consent));
        Assert.False(GitTrust.Trusts(consent, @"C:\repo", Folder));
        Assert.True(GitTrust.Trusts(consent, @"C:\repo", Folder with { FileId = "5" }));

        foreach (var lasting in new[] { "NTFS", "ReFS", "ntfs" })
        {
            Assert.True(FolderIdentity.IsLasting(lasting, remote: false), lasting);
            Assert.False(FolderIdentity.IsLasting(lasting, remote: true), lasting);
            var shared = new FolderIdentity(lasting, "0000000000000001", "00000000000000000000000000000002", Remote: true);
            Assert.False(GitTrust.Keep(consent, @"\\server\share\repo", shared, "6.0.0", When));
        }

        foreach (var passing in new[] { "FAT", "FAT32", "exFAT", "UDF", "CDFS", string.Empty })
        {
            Assert.False(FolderIdentity.IsLasting(passing, remote: false), passing);
            var there = new FolderIdentity(passing, "0000000000000001", "00000000000000000000000000000002");
            Assert.False(GitTrust.Keep(consent, @"C:\stick", there, "6.0.0", When));
            Assert.False(GitTrust.Trusts(consent, @"C:\stick", there));
        }

        Assert.False(new FolderIdentity("NTFS", "0000000000000001", string.Empty).Lasting);
        Assert.False(GitTrust.Keep(consent, @"C:\stick", null, "6.0.0", When));
        Assert.Single(Consent.Read(consent));
    }

    /// <summary>
    /// Bundle AX-5.6: the consent file is plain data. An answer written into it by hand counts for the .git it names,
    /// and for no other; one without the identity counts for nothing.
    /// </summary>
    [Fact]
    public void The_consent_file_is_plain_data_a_hand_edit_is_used()
    {
        using var temp = new TempFolder("axgit-settings");
        var consent = temp.File("consent.json", $$"""
            {"items": [
              {"app": "axGIT", "target": "Git in the repository C:\\elsewhere", "version": "1", "when": "2026-12-02T00:00:00", "mark": "{{Folder.Text}}"},
              {"app": "axGIT", "target": "Git in the repository C:\\no-identity", "version": "1", "when": "2026-12-02T00:00:00"}
            ]}
            """);
        Assert.True(GitTrust.Trusts(consent, @"C:\elsewhere", Folder));
        Assert.False(GitTrust.Trusts(consent, @"C:\elsewhere", Folder with { FileId = "1" }));
        Assert.False(GitTrust.Trusts(consent, @"C:\no-identity", Folder));
    }

    /// <summary>
    /// An axGIT.json of before 2026-12-02 (its answers in <c>trusted</c>, and before that marked, or bare paths in
    /// <c>trustedRepositories</c>): none of them trusts, the other values are read as they stand, a seal is passed over,
    /// and the next change writes none of them back.
    /// </summary>
    [Fact]
    public void An_old_settings_files_answers_trust_nothing_and_are_never_written_again()
    {
        using var temp = new TempFolder("axgit-settings");
        var consent = Path.Combine(temp.Path, "consent.json");
        var path = temp.File("axGIT.json", $$"""
            {"fontSize": 14, "recentRepositories": ["C:\\repo"], "seal": "c2VhbCBvZiBhbiBlYXJsaWVyIHZlcnNpb24=",
             "trusted": [{"path": "C:\\repo", "identity": "{{Folder.Text}}"}, {"path": "C:\\before", "identity": "{{Folder.Text}}", "risks": "0123456789ABCDEF"}],
             "trustedRepositories": ["C:\\repo"]}
            """);
        var settings = GitSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal(14, settings.FontSize);
        Assert.Equal([@"C:\repo"], settings.RecentRepositories);
        Assert.False(GitTrust.Trusts(consent, @"C:\repo", Folder));

        Assert.True(settings.Change(path, changed => ((GitSettings)changed).FontSize = 16));
        var text = File.ReadAllText(path);
        Assert.DoesNotContain("trusted", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"seal\"", text, StringComparison.Ordinal);
        Assert.Contains("\"fontSize\": 16", text, StringComparison.Ordinal);
        Assert.False(File.Exists(consent));
    }
}
