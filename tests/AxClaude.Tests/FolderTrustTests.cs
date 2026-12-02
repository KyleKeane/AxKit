using AxClaude.Core;
using AxClaude.Core.Streaming;
using AxKit.Core;

namespace AxClaude.Tests;

/// <summary>
/// The trust of a folder for Claude Code over its stream, remembered per folder (docs/axClaude/stream-mode.md SM-7.1;
/// the maintainer's decision CC-D5 of 2026-12-01): the rule (<see cref="FolderTrust"/>) and its list in the sealed
/// settings, where a folder written in by another program is not trusted.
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
    public void Trusted_folders_are_kept_under_the_seal()
    {
        using var temp = new TempFolder("axclaude-trust");
        var path = Path.Combine(temp.Path, "axClaude.json");
        var settings = new AppSettings { TrustedFolders = [@"C:\work"] };
        settings.Save(path);
        Assert.True(SettingsText.HasSeal(path));

        var loaded = AppSettings.Load(path, out var error);
        Assert.Null(error);
        Assert.Equal([@"C:\work"], loaded.TrustedFolders);

        // A folder written in by another program is not trusted, nor is any other of the list.
        SettingsText.Change(path, whole => whole["trustedFolders"] = new System.Text.Json.Nodes.JsonArray(@"C:\work", @"C:\elsewhere"));
        loaded = AppSettings.Load(path, out error);
        Assert.Empty(loaded.TrustedFolders);
        Assert.StartsWith(AppSettings.TrustedFoldersNotUsed, error, StringComparison.Ordinal);
        Assert.True(SettingsSeal.IsRefusal(error!));
    }

    [Fact]
    public void Trusted_folders_in_a_file_without_a_seal_are_not_used()
    {
        using var temp = new TempFolder("axclaude-trust");
        var path = temp.File("axClaude.json", """{"trustedFolders": ["C:\\work"], "speakToolCalls": true}""");
        var loaded = AppSettings.Load(path, out var error);
        Assert.Empty(loaded.TrustedFolders);
        Assert.True(loaded.SpeakToolCalls);
        Assert.StartsWith(AppSettings.TrustedFoldersNotUsed, error, StringComparison.Ordinal);
    }

    /// <summary>A trust forgotten in one window is not written back by another that still held it: each change goes over the file's list (<see cref="AppSettings.Saved"/>).</summary>
    [Fact]
    public void A_forgotten_folder_is_not_trusted_again_by_another_windows_list()
    {
        using var temp = new TempFolder("axclaude-trust");
        var path = Path.Combine(temp.Path, "axClaude.json");
        new AppSettings { TrustedFolders = [@"C:\a", @"C:\b"] }.Save(path);
        var other = AppSettings.Load(path, out _);

        // This window forgets a, over the file's list.
        var mine = AppSettings.Load(path, out _);
        mine.TrustedFolders = FolderTrust.Forgotten(AppSettings.Saved(path)!.TrustedFolders, @"C:\a");
        mine.Save(path);

        // The other window, which still holds a, trusts c, over the file's list as it is now.
        other.TrustedFolders = FolderTrust.Trusted(AppSettings.Saved(path)!.TrustedFolders, @"C:\c");
        other.Save(path);

        Assert.Equal([@"C:\c", @"C:\b"], AppSettings.Load(path, out _).TrustedFolders);
    }
}
