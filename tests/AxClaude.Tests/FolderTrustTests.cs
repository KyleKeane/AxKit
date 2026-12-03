using AxClaude.Core;
using AxClaude.Core.Streaming;
using AxKit.Core;

namespace AxClaude.Tests;

/// <summary>
/// The trust of a folder for Claude Code over its stream, remembered per folder (docs/axClaude/stream-mode.md SM-7.1;
/// the maintainer's decision CC-D5 of 2026-12-01): the rule (<see cref="FolderTrust"/>) and its list in the
/// settings, a plain file (bundle AX-5.6).
/// </summary>
public sealed class FolderTrustTests
{
    [Fact]
    public void A_folder_is_trusted_once_first_and_forgotten_alone()
    {
        var trusted = FolderTrust.Trusted([], @"C:\work");
        Assert.True(FolderTrust.IsTrusted(trusted, @"c:\WORK\"));
        Assert.False(FolderTrust.IsTrusted(trusted, @"C:\work2"));
        Assert.False(FolderTrust.IsTrusted(null, @"C:\work"));

        trusted = FolderTrust.Trusted(trusted, @"C:\other");
        trusted = FolderTrust.Trusted(trusted, @"c:\work\");
        Assert.Equal([@"c:\work\", @"C:\other"], trusted);

        trusted = FolderTrust.Forgotten(trusted, @"C:\WORK");
        Assert.Equal([@"C:\other"], trusted);
        Assert.Empty(FolderTrust.Forgotten(null, @"C:\other"));
    }

    [Fact]
    public void A_list_from_a_file_keeps_full_paths_alone_each_once()
    {
        Assert.Equal([@"C:\a", @"\\server\share\b"], FolderTrust.Sound([@"C:\a", "", "  ", "relative", @"c:\A\", @"\\server\share\b", @"C:a"]));
        Assert.Empty(FolderTrust.Sound(null));
    }

    [Fact]
    public void Trusted_folders_are_kept_in_the_settings()
    {
        using var temp = new TempFolder("axclaude-trust");
        var path = Path.Combine(temp.Path, "axClaude.json");
        Assert.True(new AppSettings().Change(path, settings => ((AppSettings)settings).Trust(@"C:\work", trust: true)));

        var loaded = AppSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal([@"C:\work"], loaded.TrustedFolders);
    }

    /// <summary>Bundle AX-5.6: what the file says is used, whoever wrote it; a seal an earlier version wrote is passed over.</summary>
    [Fact]
    public void The_file_is_plain_data_a_hand_edit_is_used_and_an_old_seal_member_is_passed_over()
    {
        using var temp = new TempFolder("axclaude-trust");
        var path = temp.File("axClaude.json", """{"trustedFolders": ["C:\\work", "C:\\elsewhere"], "claudePath": "C:\\tools\\claude.exe", "seal": "c2VhbCBvZiBhbiBlYXJsaWVyIHZlcnNpb24=", "speakToolCalls": true}""");
        var loaded = AppSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal([@"C:\work", @"C:\elsewhere"], loaded.TrustedFolders);
        Assert.Equal(@"C:\tools\claude.exe", loaded.ClaudePath);
        Assert.True(loaded.SpeakToolCalls);
        Assert.False(File.Exists(path + ".changed"));
    }

    /// <summary>
    /// The second look at 1efae85d, L1: a trust change is made on the list the file holds at the change, so a folder
    /// another window forgot is not trusted again by this window's old list, and another window's trust is kept.
    /// </summary>
    [Fact]
    public void A_trust_change_is_made_on_the_files_list_and_never_brings_a_forgotten_folder_back()
    {
        using var temp = new TempFolder("axclaude-trust");
        var path = Path.Combine(temp.Path, "axClaude.json");
        File.WriteAllText(path, """{"trustedFolders": ["C:\\a", "C:\\b"]}""");
        var mine = AppSettings.Load(path, out _);
        var other = AppSettings.Load(path, out _);

        Assert.True(other.Change(path, settings => ((AppSettings)settings).Trust(@"C:\b", trust: false)));
        Assert.True(mine.Change(path, settings => ((AppSettings)settings).Trust(@"C:\c", trust: true)));

        Assert.Equal([@"C:\c", @"C:\a"], AppSettings.Load(path, out _).TrustedFolders);
    }
}
