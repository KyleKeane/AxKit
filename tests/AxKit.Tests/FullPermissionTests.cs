using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// Full permission for Claude Code in a folder (docs/axChatCloud/SPEC.md FR-14.7; the maintainer's decision of
/// 2026-12-18): one agreement per folder in the bundle's consent file (<see cref="FullPermission"/>), kept as the
/// folder's trust is (<see cref="FolderTrust"/>, FolderTrustTests) and apart from it, read fresh by every reader.
/// </summary>
[Trait("Holds", "trust")]
public sealed class FullPermissionTests
{
    [Fact]
    public void Full_permission_is_one_folders_agreement_found_by_a_second_reader_and_withdrawn_alone()
    {
        using var temp = new TempFolder("axchatcloud-full");
        var consent = Path.Combine(temp.Path, "consent.json");
        Assert.False(FullPermission.IsGiven(consent, @"C:\work"));

        Assert.True(FullPermission.Give(consent, @"C:\work", "6.1.0", new DateTime(2026, 12, 18)));
        // Another window reads the same file: the same folder whatever its case and a separator at its end; no other.
        Assert.True(FullPermission.IsGiven(consent, @"c:\WORK\"));
        Assert.False(FullPermission.IsGiven(consent, @"C:\work2"));

        // The folder's trust is another agreement of the same app: full permission trusts no folder, and the trust gives
        // no full permission.
        Assert.False(FolderTrust.IsTrusted(consent, @"C:\work"));
        Assert.True(FolderTrust.Trust(consent, @"C:\other", "6.1.0", new DateTime(2026, 12, 18)));
        Assert.False(FullPermission.IsGiven(consent, @"C:\other"));
        Assert.Equal(FolderTrust.App, FullPermission.App);
        Assert.Equal(Consent.ChatCloudApp, FullPermission.App);

        // Switched off: withdrawn, and the trust beside it stays.
        Assert.True(FolderTrust.Trust(consent, @"C:\work", "6.1.0", new DateTime(2026, 12, 18)));
        Assert.True(FullPermission.Withdraw(consent, @"C:\WORK"));
        Assert.False(FullPermission.IsGiven(consent, @"C:\work"));
        Assert.True(FolderTrust.IsTrusted(consent, @"C:\work"));

        // About, Licence lists it in its own words.
        Assert.True(FullPermission.Give(consent, @"C:\work", "6.1.0", new DateTime(2026, 12, 18)));
        Assert.Equal(
            "axChatCloud, Full permission for Claude Code in the folder C:\\work, 18 December 2026, axKit 6.1.0",
            Consent.Line(Consent.Read(consent).Single(item => item.Target == FullPermission.Target(@"C:\work\"))));
    }

    /// <summary>A yes or a withdrawal the consent file does not take says so, and changes nothing there.</summary>
    [Fact]
    public void A_give_or_a_withdrawal_the_file_does_not_take_answers_false_and_leaves_the_file()
    {
        using var temp = new TempFolder("axchatcloud-full");
        var consent = Path.Combine(temp.Path, "consent.json");
        Assert.True(FullPermission.Give(consent, @"C:\work", "6.1.0", new DateTime(2026, 12, 18)));
        File.SetAttributes(consent, FileAttributes.ReadOnly);
        try
        {
            Assert.False(FullPermission.Give(consent, @"C:\elsewhere", "6.1.0", new DateTime(2026, 12, 18)));
            Assert.False(FullPermission.Withdraw(consent, @"C:\work"));
            Assert.True(FullPermission.IsGiven(consent, @"C:\work"));
            Assert.False(FullPermission.IsGiven(consent, @"C:\elsewhere"));
        }
        finally
        {
            File.SetAttributes(consent, FileAttributes.Normal);
        }
    }
}
