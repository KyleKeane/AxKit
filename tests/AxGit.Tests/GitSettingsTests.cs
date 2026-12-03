using AxGit.Core;

namespace AxGit.Tests;

/// <summary>
/// The repositories the user said to run git in, and what each answer is kept with (SPEC.md AG-1.6, AG-8.1): the
/// repository's path and its .git's identity (<see cref="FolderIdentity"/>), nothing else since the prune of
/// 2026-11-30; another .git at the same path is asked about as a new one; a file of before, whose trusts were kept
/// with a mark of what axGIT's own reading found, is asked about once more; and the file is plain data (bundle
/// AX-5.6). Identities made up stand for the real ones.
/// </summary>
public sealed class GitSettingsTests
{
    /// <summary>A .git on NTFS, whose identity lasts.</summary>
    private static readonly FolderIdentity Folder = new("NTFS", "9CC676A6C6768076", "0000000000000000003C0000000B00E3");

    private static string Saved(TempFolder temp)
    {
        var path = Path.Combine(temp.Path, "axGIT.json");
        var settings = new GitSettings { FontSize = 14 };
        settings.RememberRepository(@"C:\repo");
        settings.Trust(@"C:\repo", Folder);
        SettingsText.Write(path, settings);
        return path;
    }

    [Fact]
    public void A_file_loads_as_it_was_saved()
    {
        using var temp = new TempFolder("axgit-settings");
        var path = Saved(temp);
        Assert.DoesNotContain("trustedRepositories", File.ReadAllText(path));
        Assert.DoesNotContain("risks", File.ReadAllText(path));
        Assert.DoesNotContain("seal", File.ReadAllText(path));

        var settings = GitSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.True(settings.Trusts(@"c:\REPO", Folder));

        // The window's way: the answer made on the file's list, which keeps the other.
        Assert.True(new GitSettings().Change(path, changed => ((GitSettings)changed).Trust(@"C:\other", Folder with { FileId = "2" })));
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

    /// <summary>
    /// Bundle AX-5.6: what the file says is used, whoever wrote it. An answer written by hand counts for the .git it
    /// names, and for no other; one without an identity counts for nothing; a seal an earlier version wrote is
    /// passed over.
    /// </summary>
    [Fact]
    public void The_file_is_plain_data_a_hand_edit_is_used_and_an_old_seal_member_is_passed_over()
    {
        using var temp = new TempFolder("axgit-settings");
        var path = Saved(temp);
        SettingsText.Change(path, whole =>
        {
            whole["seal"] = "c2VhbCBvZiBhbiBlYXJsaWVyIHZlcnNpb24=";
            whole["trusted"]!.AsArray().Add(new System.Text.Json.Nodes.JsonObject { ["path"] = @"C:\elsewhere", ["identity"] = Folder.Text });
            whole["trusted"]!.AsArray().Add(new System.Text.Json.Nodes.JsonObject { ["path"] = @"C:\no-identity" });
        });

        var settings = GitSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.True(settings.Trusts(@"C:\repo", Folder));
        Assert.True(settings.Trusts(@"C:\elsewhere", Folder));
        Assert.False(settings.Trusts(@"C:\elsewhere", Folder with { FileId = "1" }));
        Assert.False(settings.Trusts(@"C:\no-identity", Folder));
        Assert.Equal(14, settings.FontSize);
        Assert.False(File.Exists(path + ".changed"));
    }

    /// <summary>
    /// A file written before the prune, its trusts kept with a mark (and before that without an identity, or as bare
    /// paths): every one of its trusts is dropped, and the repository asked about once more with the one question.
    /// </summary>
    [Fact]
    public void The_trusts_of_a_file_of_before_are_asked_about_again()
    {
        using var temp = new TempFolder("axgit-settings");
        var path = Path.Combine(temp.Path, "axGIT.json");
        var older = new GitSettings();
        older.RememberRepository(@"C:\repo");
        older.Trusted.Add(new TrustedRepository(@"C:\repo", Folder.Text) { Risks = "0123456789ABCDEF" });
        older.Trusted.Add(new TrustedRepository(@"C:\before-identities") { Risks = "0123456789ABCDEF" });
        SettingsText.Write(path, older);
        Assert.Contains("\"risks\"", File.ReadAllText(path));

        var settings = GitSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Empty(settings.Trusted);
        Assert.False(settings.Trusts(@"C:\repo", Folder));
        Assert.Equal([@"C:\repo"], settings.RecentRepositories);
        Assert.True(settings.Change(path, changed => ((GitSettings)changed).Trust(@"C:\repo", Folder)));
        Assert.DoesNotContain("\"risks\"", File.ReadAllText(path));
        settings = GitSettings.Load(path, out error);
        Assert.Null(error);
        Assert.True(settings.Trusts(@"C:\repo", Folder));

        // The bare paths of the oldest files: read, dropped.
        var bare = temp.File("bare.json", """{"recentRepositories":["C:\\repo"],"trustedRepositories":["C:\\repo"]}""");
        settings = GitSettings.Load(bare, out error);
        Assert.Null(error);
        Assert.Empty(settings.Trusted);
    }
}
