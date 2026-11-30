using AxGit.Core;
using AxKit.Core;

namespace AxGit.Tests;

/// <summary>
/// The seal over the repositories the user said to run git in, and what each answer is kept with (SPEC.md AG-1.6,
/// AG-8.1a, bundle AX-5.6): the repository's path and its .git's identity (<see cref="FolderIdentity"/>), nothing
/// else since the prune of 2026-11-30; a repository something other than axKit wrote into the list is asked about;
/// another .git at the same path is asked about as a new one; and a file of before, whose trusts were kept with a
/// mark of what axGIT's own reading found, keeps its seal and is asked about once more. Identities made up stand for
/// the real ones.
/// </summary>
public sealed class GitSealTests
{
    /// <summary>A .git on NTFS, whose identity lasts.</summary>
    private static readonly FolderIdentity Folder = new("NTFS", "9CC676A6C6768076", "0000000000000000003C0000000B00E3");

    private static string Saved(TempFolder temp)
    {
        var path = Path.Combine(temp.Path, "axGIT.json");
        var settings = new GitSettings { FontSize = 14 };
        settings.RememberRepository(@"C:\repo");
        settings.Trust(@"C:\repo", Folder);
        settings.Save(path);
        return path;
    }

    [Fact]
    public void A_sealed_file_loads_as_it_was_saved()
    {
        using var temp = new TempFolder("axgit-seal");
        var path = Saved(temp);
        Assert.True(SettingsText.HasSeal(path));
        Assert.DoesNotContain("trustedRepositories", File.ReadAllText(path));
        Assert.DoesNotContain("risks", File.ReadAllText(path));

        var settings = GitSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.True(settings.Trusts(@"c:\REPO", Folder));

        // Another answer through the window is sealed again by its save.
        Assert.True(settings.Trust(@"C:\other", Folder with { FileId = "2" }));
        settings.Save(path);
        settings = GitSettings.Load(path, out error);
        Assert.Null(error);
        Assert.True(settings.Trusts(@"C:\other", Folder with { FileId = "2" }));
        Assert.True(settings.Trusts(@"C:\repo", Folder));
    }

    /// <summary>
    /// An answer is for the .git it was given for: another one at the same path (a clone made again) is asked about;
    /// a volume whose identities do not last (FAT, exFAT, a share, whatever file system it reports) keeps no answer,
    /// and such a repository is asked about at every opening. Decided from the identities: no such volume here.
    /// </summary>
    [Fact]
    public void An_answer_holds_only_for_the_git_folder_it_was_given_for()
    {
        var settings = new GitSettings();
        Assert.False(settings.Trusts(@"C:\repo", Folder));
        Assert.True(settings.Trust(@"C:\repo", Folder));
        Assert.False(settings.Trust(@"C:\repo", Folder));
        Assert.Single(settings.Trusted);
        Assert.False(settings.Trusts(@"C:\repo", Folder with { FileId = "0000000000000000003C0000000B00E4" }));
        Assert.False(settings.Trusts(@"C:\repo", null));
        Assert.False(settings.Trusts(@"C:\elsewhere", Folder));

        // Answered again for the new one: one entry, for it.
        Assert.True(settings.Trust(@"C:\repo", Folder with { FileId = "5" }));
        Assert.Single(settings.Trusted);
        Assert.False(settings.Trusts(@"C:\repo", Folder));

        foreach (var lasting in new[] { "NTFS", "ReFS", "ntfs" })
        {
            Assert.True(FolderIdentity.IsLasting(lasting, remote: false), lasting);
            Assert.False(FolderIdentity.IsLasting(lasting, remote: true), lasting);
            var shared = new FolderIdentity(lasting, "0000000000000001", "00000000000000000000000000000002", Remote: true);
            Assert.False(settings.Trust(@"\\server\share\repo", shared));
        }

        foreach (var passing in new[] { "FAT", "FAT32", "exFAT", "UDF", "CDFS", string.Empty })
        {
            Assert.False(FolderIdentity.IsLasting(passing, remote: false), passing);
            var there = new FolderIdentity(passing, "0000000000000001", "00000000000000000000000000000002");
            Assert.False(settings.Trust(@"C:\stick", there));
            Assert.False(settings.Trusts(@"C:\stick", there));
        }

        Assert.False(new FolderIdentity("NTFS", "0000000000000001", string.Empty).Lasting);
        Assert.False(settings.Trust(@"C:\stick", null));
    }

    [Fact]
    public void A_repository_added_by_hand_is_not_trusted_and_the_other_settings_stay()
    {
        using var temp = new TempFolder("axgit-seal");
        var path = Saved(temp);
        SettingsText.Change(path, whole => whole["trusted"]!.AsArray().Add(new System.Text.Json.Nodes.JsonObject { ["path"] = @"C:\elsewhere", ["identity"] = Folder.Text }));

        var settings = GitSettings.Load(path, out var error);
        Assert.Equal(GitSettings.TrustNotUsed + " " + SettingsSeal.CopyKept, error);
        Assert.True(SettingsSeal.IsRefusal(error!));
        Assert.Empty(settings.Trusted);
        Assert.False(settings.Trusts(@"C:\elsewhere", Folder));
        Assert.False(settings.Trusts(@"C:\repo", Folder));
        Assert.Equal(14, settings.FontSize);
        Assert.Equal([@"C:\repo"], settings.RecentRepositories);

        // The older key written into a sealed file is refused the same way.
        path = Saved(temp);
        SettingsText.Change(path, whole => whole["trustedRepositories"] = new System.Text.Json.Nodes.JsonArray(@"C:\elsewhere"));
        GitSettings.Load(path, out error);
        Assert.Equal(GitSettings.TrustNotUsed + " " + SettingsSeal.CopyKept, error);

        // An identity changed by hand, to make the answer fit another .git: refused; and one taken out.
        path = Saved(temp);
        SettingsText.Change(path, whole => whole["trusted"]![0]!["identity"] = (Folder with { FileId = "1" }).Text);
        GitSettings.Load(path, out error);
        Assert.Equal(GitSettings.TrustNotUsed + " " + SettingsSeal.CopyKept, error);
        path = Saved(temp);
        SettingsText.Change(path, whole => whole["trusted"]![0]!.AsObject().Remove("identity"));
        GitSettings.Load(path, out error);
        Assert.Equal(GitSettings.TrustNotUsed + " " + SettingsSeal.CopyKept, error);

        // Taking the seal out is no way around it.
        path = Saved(temp);
        SettingsText.RemoveSeal(path);
        settings = GitSettings.Load(path, out error);
        Assert.Equal(GitSettings.TrustNotUsed + " " + SettingsSeal.CopyKept, error);
        Assert.False(settings.Trusts(@"C:\repo", Folder));
    }

    /// <summary>
    /// A file sealed before the prune, its trusts kept with a mark (and before that without an identity, or as bare
    /// paths before the seal): it keeps its seal, so the update brings no refusal, and every one of its trusts is
    /// dropped, the repository asked about once more with the one question; the next save seals what is kept now.
    /// </summary>
    [Fact]
    public void A_file_of_before_keeps_its_seal_and_its_trusts_are_asked_about_again()
    {
        using var temp = new TempFolder("axgit-seal");
        var path = Path.Combine(temp.Path, "axGIT.json");
        var older = new GitSettings();
        older.RememberRepository(@"C:\repo");
        older.Trusted.Add(new TrustedRepository(@"C:\repo", Folder.Text) { Risks = "0123456789ABCDEF" });
        older.Trusted.Add(new TrustedRepository(@"C:\before-identities") { Risks = "0123456789ABCDEF" });
        older.Save(path);
        Assert.Contains("\"risks\"", File.ReadAllText(path));

        var settings = GitSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Empty(settings.Trusted);
        Assert.False(settings.Trusts(@"C:\repo", Folder));
        Assert.Equal([@"C:\repo"], settings.RecentRepositories);
        Assert.True(settings.Trust(@"C:\repo", Folder));
        settings.Save(path);
        Assert.DoesNotContain("\"risks\"", File.ReadAllText(path));
        settings = GitSettings.Load(path, out error);
        Assert.Null(error);
        Assert.True(settings.Trusts(@"C:\repo", Folder));

        // A file from before the seal, its bare paths: read, dropped, no refusal.
        var bare = temp.File("bare.json", """{"recentRepositories":["C:\\repo"],"trustedRepositories":["C:\\repo"]}""");
        settings = GitSettings.Load(bare, out error);
        Assert.Null(error);
        Assert.Empty(settings.Trusted);
    }
}
