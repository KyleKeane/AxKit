using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The trust of a folder for Claude Code over its stream, remembered per folder (docs/axClaude/stream-mode.md SM-7.1;
/// the maintainer's decision CC-D5): an agreement in the bundle's consent file (bundle AX-11.5a, <see cref="FolderTrust"/>),
/// read fresh by every reader.
/// </summary>
public sealed class FolderTrustTests
{
    [Fact]
    public void A_folder_trusted_is_found_by_a_second_reader_at_once_and_a_forgotten_one_is_not()
    {
        using var temp = new TempFolder("axclaude-trust");
        var consent = Path.Combine(temp.Path, "consent.json");
        Assert.False(FolderTrust.IsTrusted(consent, @"C:\work"));

        Assert.True(FolderTrust.Trust(consent, @"C:\work", "6.0.0", new DateTime(2026, 12, 2)));
        // Another window reads the same file: the same folder whatever its case and a separator at its end; no other.
        Assert.True(FolderTrust.IsTrusted(consent, @"c:\WORK\"));
        Assert.False(FolderTrust.IsTrusted(consent, @"C:\work2"));
        Assert.True(FolderTrust.Trust(consent, @"C:\other", "6.0.0", new DateTime(2026, 12, 2)));

        // The program's own agreement beside it is another one: the folder's forgetting leaves it, and it trusts no folder.
        Assert.True(Consent.Record(consent, FolderTrust.App, ConsentTarget.ClaudeCode.Program, "6.0.0", new DateTime(2026, 12, 2)));
        Assert.True(FolderTrust.Forget(consent, @"C:\WORK"));
        Assert.False(FolderTrust.IsTrusted(consent, @"C:\work"));
        Assert.True(FolderTrust.IsTrusted(consent, @"C:\other"));
        Assert.True(Consent.Given(consent, "axClaude", "Claude Code"));
        Assert.Equal("axClaude, Claude Code in the folder C:\\other, 2 December 2026, axKit 6.0.0", Consent.Line(Consent.Read(consent).First(item => item.Target.EndsWith("other", StringComparison.Ordinal))));
    }

    /// <summary>A yes or a forget the consent file does not take says so, and changes nothing there.</summary>
    [Fact]
    public void A_trust_or_a_forget_the_file_does_not_take_answers_false_and_leaves_the_file()
    {
        using var temp = new TempFolder("axclaude-trust");
        var consent = Path.Combine(temp.Path, "consent.json");
        Assert.True(FolderTrust.Trust(consent, @"C:\work", "6.0.0", new DateTime(2026, 12, 2)));
        File.SetAttributes(consent, FileAttributes.ReadOnly);
        try
        {
            Assert.False(FolderTrust.Trust(consent, @"C:\elsewhere", "6.0.0", new DateTime(2026, 12, 2)));
            Assert.False(FolderTrust.Forget(consent, @"C:\work"));
            Assert.True(FolderTrust.IsTrusted(consent, @"C:\work"));
            Assert.False(FolderTrust.IsTrusted(consent, @"C:\elsewhere"));
        }
        finally
        {
            File.SetAttributes(consent, FileAttributes.Normal);
        }
    }
}
