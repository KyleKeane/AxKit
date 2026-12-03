using AxClaude.Core;
using AxClaude.Core.Streaming;
using AxKit.Core;

namespace AxClaude.Tests;

/// <summary>
/// The trust of a folder for Claude Code over its stream, remembered per folder (docs/axClaude/stream-mode.md SM-7.1;
/// the maintainer's decision CC-D5 of 2026-12-01): since 2026-12-02 an agreement in the bundle's consent file (bundle
/// AX-11.5a, <see cref="FolderTrust"/>), read fresh by every reader; an older settings file's list trusts nothing.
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

    /// <summary>The second look at 6c130610, M1 and M2: a yes or a forget the consent file does not take says so, and changes nothing there.</summary>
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

    /// <summary>
    /// An axClaude.json of before 2026-12-02 with its list of trusted folders: the list trusts nothing, its other
    /// values are read as they stand (bundle AX-5.6), and the next change does not write the list back.
    /// </summary>
    [Fact]
    public void An_old_settings_files_trusted_folders_trust_nothing_and_are_never_written_again()
    {
        using var temp = new TempFolder("axclaude-trust");
        var consent = Path.Combine(temp.Path, "consent.json");
        var path = temp.File("axClaude.json", """{"trustedFolders": ["C:\\work", "C:\\elsewhere"], "claudePath": "C:\\tools\\claude.exe", "seal": "c2VhbCBvZiBhbiBlYXJsaWVyIHZlcnNpb24=", "speakToolCalls": true}""");
        var loaded = AppSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal(@"C:\tools\claude.exe", loaded.ClaudePath);
        Assert.True(loaded.SpeakToolCalls);
        Assert.False(FolderTrust.IsTrusted(consent, @"C:\work"));

        Assert.True(loaded.Change(path, settings => ((AppSettings)settings).SpeakToolCalls = false));
        var text = File.ReadAllText(path);
        Assert.DoesNotContain("trustedFolders", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"seal\"", text, StringComparison.Ordinal);
        Assert.Contains("claude.exe", text, StringComparison.Ordinal);
        Assert.False(File.Exists(consent));
    }
}
