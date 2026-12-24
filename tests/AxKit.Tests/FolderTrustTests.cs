using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The trust of a folder for Claude Code over its stream, remembered per folder (docs/axChatCloud/stream-mode.md SM-7.1;
/// the maintainer's decision CC-D5): an agreement in the bundle's consent file (bundle AX-11.5a, <see cref="FolderTrust"/>),
/// read fresh by every reader.
/// </summary>
[Trait("Holds", "trust")]
public sealed class FolderTrustTests
{
    [Fact]
    public void A_folder_trusted_is_found_by_a_second_reader_at_once_and_a_forgotten_one_is_not()
    {
        using var temp = new TempFolder("axchatcloud-trust");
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
        Assert.True(Consent.Given(consent, Consent.ChatCloudApp, "Claude Code"));
        Assert.Equal("axChatCloud, Claude Code in the folder C:\\other, 2 December 2026, axKit 6.0.0", Consent.Line(Consent.Read(consent).First(item => item.Target.EndsWith("other", StringComparison.Ordinal))));
    }

    /// <summary>
    /// AX-11.5, the rename of axClaude to axChatCloud: the App axChatCloud's agreements are kept under is "axClaude",
    /// byte for byte, apart from the name the window says, so that the yes to Claude Code and every folder trusted
    /// before the rename still count. The window base, FolderTrust and axHelp read it from the one constant through
    /// <see cref="App.ConsentApp"/>; every other app keeps its agreements under its name.
    /// </summary>
    [Fact]
    public void The_consent_key_of_axChatCloud_keeps_its_bytes_apart_from_the_spoken_name()
    {
        Assert.Equal(new byte[] { 0x61, 0x78, 0x43, 0x6C, 0x61, 0x75, 0x64, 0x65 }, System.Text.Encoding.UTF8.GetBytes(Consent.ChatCloudApp));
        var chatCloud = Dispatch.Of(Dispatch.AxChatCloud);
        Assert.Equal(Consent.ChatCloudApp, chatCloud.ConsentApp);
        Assert.Equal(Consent.ChatCloudApp, chatCloud.ConsentName);
        Assert.Equal(Consent.ChatCloudApp, FolderTrust.App);
        Assert.All(Dispatch.Apps.Where(app => app.Verb != Dispatch.AxChatCloud), app => Assert.Equal(app.Name, app.ConsentApp));

        // A yes written before the rename, under "axClaude", is the yes the app reads now.
        using var temp = new TempFolder("axchatcloud-consent");
        var consent = Path.Combine(temp.Path, "consent.json");
        File.WriteAllText(consent, """{ "items": [ { "app": "axClaude", "target": "Claude Code", "version": "5.10.0", "when": "2026-11-18T10:00:00" }, { "app": "axClaude", "target": "Claude Code in the folder C:\\work", "version": "5.10.0", "when": "2026-11-18T10:00:00" } ] }""");
        Assert.True(Consent.Given(consent, chatCloud.ConsentApp, ConsentTarget.ClaudeCode.Program));
        Assert.True(FolderTrust.IsTrusted(consent, @"C:\work"));

        // The sources take the key from there, never from the name: the window base, FolderTrust and axHelp.
        var root = SourceTexts.RepositoryRoot();
        var form = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Consent.cs"));
        Assert.Contains("Dispatch.ByName(AppName)?.ConsentApp ?? AppName", form, StringComparison.Ordinal);
        Assert.Contains("Consent.Given(AppPaths.ConsentFile, key, target.Program, target.Mark)", form, StringComparison.Ordinal);
        Assert.Contains("Consent.Record(AppPaths.ConsentFile, key, target.Program", form, StringComparison.Ordinal);
        var help = File.ReadAllText(Path.Combine(root, "src", "AxHelp", "HelpForm.cs"));
        Assert.Contains("Dispatch.Of(Dispatch.AxChatCloud).ConsentApp, ConsentTarget.ClaudeCode.Program", help, StringComparison.Ordinal);
    }

    /// <summary>A yes or a forget the consent file does not take says so, and changes nothing there.</summary>
    [Fact]
    public void A_trust_or_a_forget_the_file_does_not_take_answers_false_and_leaves_the_file()
    {
        using var temp = new TempFolder("axchatcloud-trust");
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
