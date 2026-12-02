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

    /// <summary>A trust forgotten in one window is not written back by another that still held it: each change goes over the file's list as the save finds it (<see cref="AppSettings.ChangeTrust"/>).</summary>
    [Fact]
    public void A_forgotten_folder_is_not_trusted_again_by_another_windows_list()
    {
        using var temp = new TempFolder("axclaude-trust");
        var path = Path.Combine(temp.Path, "axClaude.json");
        new AppSettings { TrustedFolders = [@"C:\a", @"C:\b"] }.Save(path);
        var other = AppSettings.Load(path, out _);

        // This window forgets a, over the file's list.
        var mine = AppSettings.Load(path, out _);
        mine.ChangeTrust(@"C:\a", trust: false);
        mine.Save(path);

        // The other window, which still holds a, trusts c, over the file's list as it is at its save.
        other.ChangeTrust(@"C:\c", trust: true);
        Assert.Equal([@"C:\c", @"C:\a", @"C:\b"], other.TrustedFolders);
        other.Save(path);

        Assert.Equal([@"C:\c", @"C:\b"], AppSettings.Load(path, out _).TrustedFolders);
    }

    /// <summary>
    /// L1 of the second look at 1efae85d: the change is made over the file's list inside the save's mutex, so a forget
    /// another window saved after this one changed its list in memory is not undone; and a trust followed by a forget
    /// in one window ends forgotten.
    /// </summary>
    [Fact]
    public void A_trust_is_made_over_the_files_list_at_the_save()
    {
        using var temp = new TempFolder("axclaude-trust");
        var path = Path.Combine(temp.Path, "axClaude.json");
        new AppSettings { TrustedFolders = [@"C:\a", @"C:\b"] }.Save(path);
        var mine = AppSettings.Load(path, out _);
        mine.ChangeTrust(@"C:\c", trust: true);
        Assert.Equal([@"C:\c", @"C:\a", @"C:\b"], mine.TrustedFolders);

        // Another window forgets b before this one's save.
        var other = AppSettings.Load(path, out _);
        other.ChangeTrust(@"C:\b", trust: false);
        other.Save(path);

        mine.Save(path);
        Assert.Equal([@"C:\c", @"C:\a"], AppSettings.Load(path, out _).TrustedFolders);
        Assert.Equal([@"C:\c", @"C:\a"], mine.TrustedFolders);

        // A trust and a forget of one folder, one after the other, before a save: forgotten.
        mine.ChangeTrust(@"C:\d", trust: true);
        mine.ChangeTrust(@"C:\d", trust: false);
        mine.Save(path);
        Assert.False(FolderTrust.IsTrusted(AppSettings.Load(path, out _).TrustedFolders, @"C:\d"));

        // The changes were made once: a later save of another setting writes the file's list as it is.
        other = AppSettings.Load(path, out _);
        other.ChangeTrust(@"C:\d", trust: true);
        other.Save(path);
        mine.SpeakToolCalls = !mine.SpeakToolCalls;
        mine.Save(path);
        Assert.True(FolderTrust.IsTrusted(AppSettings.Load(path, out _).TrustedFolders, @"C:\d"));
    }

    /// <summary>M1 of the second look at 1efae85d: the window's list is the file's as it is now before the trust is asked about, and before Forget.</summary>
    [Fact]
    public void The_trusted_list_is_the_files_as_it_is_now()
    {
        using var temp = new TempFolder("axclaude-trust");
        var path = Path.Combine(temp.Path, "axClaude.json");
        new AppSettings { TrustedFolders = [@"C:\a"] }.Save(path);
        var mine = AppSettings.Load(path, out _);

        // Forgotten in another window: not trusted here.
        var other = AppSettings.Load(path, out _);
        other.ChangeTrust(@"C:\a", trust: false);
        other.Save(path);
        mine.TakeTrusted(AppSettings.Saved(path)?.TrustedFolders);
        Assert.False(FolderTrust.IsTrusted(mine.TrustedFolders, @"C:\a"));

        // Trusted in another window: trusted here, so that Forget forgets it.
        other = AppSettings.Load(path, out _);
        other.ChangeTrust(@"C:\b", trust: true);
        other.Save(path);
        mine.TakeTrusted(AppSettings.Saved(path)?.TrustedFolders);
        Assert.True(FolderTrust.IsTrusted(mine.TrustedFolders, @"C:\b"));

        // A change of this window's not yet saved stays made over the file's list.
        mine.ChangeTrust(@"C:\c", trust: true);
        mine.TakeTrusted([@"C:\b"]);
        Assert.Equal([@"C:\c", @"C:\b"], mine.TrustedFolders);

        // No file's list (none, or one not read at the load): the window's own stays.
        mine.TakeTrusted(null);
        Assert.Equal([@"C:\c", @"C:\b"], mine.TrustedFolders);
    }

    /// <summary>
    /// Another axClaude window, in a process of its own, saves the file: the file changes and nothing of this
    /// process's view of it does (R-62's view is a process's own). Its save as that process writes it: the file's
    /// settings, its change, sealed.
    /// </summary>
    private static void AnotherProcessSaves(string path, string folder, bool trust)
    {
        var theirs = AppSettings.Saved(path)!;
        theirs.ChangeTrust(folder, trust);
        theirs.Seal = SettingsSeal.Of(path, SettingsSeal.Text([theirs.ClaudePath, .. theirs.TrustedFolders]));
        File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(theirs, SettingsFile.JsonOptions));
        Assert.Equal(trust, FolderTrust.IsTrusted(AppSettings.Saved(path)!.TrustedFolders, folder));
    }

    /// <summary>
    /// H2 of the second look at 3f36a19a (the look's P2): a window's trust change is written as it is, whatever the
    /// view. Trusted in one window and forgotten in the other, in both orders: the file holds the later change, and the
    /// window that made it does not trust the folder again at its next start.
    /// </summary>
    [Fact]
    public void A_trust_change_is_written_as_the_window_made_it_whatever_its_view()
    {
        using var temp = new TempFolder("axclaude-trust");
        var path = Path.Combine(temp.Path, "axClaude.json");
        new AppSettings { TrustedFolders = [@"C:\a"] }.Save(path);
        var mine = AppSettings.Load(path, out _);

        // The other window trusts b; this one, its list taken from the file, forgets it: back to its view, [a].
        AnotherProcessSaves(path, @"C:\b", trust: true);
        mine.TakeTrusted(AppSettings.Saved(path)?.TrustedFolders);
        Assert.True(FolderTrust.IsTrusted(mine.TrustedFolders, @"C:\b"));
        mine.ChangeTrust(@"C:\b", trust: false);
        mine.Save(path);
        Assert.Equal([@"C:\a"], AppSettings.Saved(path)!.TrustedFolders);
        mine.TakeTrusted(AppSettings.Saved(path)?.TrustedFolders);
        Assert.False(FolderTrust.IsTrusted(mine.TrustedFolders, @"C:\b"));

        // The other order: this window trusted b and saved; the other forgets it; this one trusts it again, which
        // brings its list back to its view.
        mine.ChangeTrust(@"C:\b", trust: true);
        mine.Save(path);
        AnotherProcessSaves(path, @"C:\b", trust: false);
        mine.TakeTrusted(AppSettings.Saved(path)?.TrustedFolders);
        Assert.False(FolderTrust.IsTrusted(mine.TrustedFolders, @"C:\b"));
        mine.ChangeTrust(@"C:\b", trust: true);
        mine.Save(path);
        Assert.Equal([@"C:\b", @"C:\a"], AppSettings.Saved(path)!.TrustedFolders);
    }

    /// <summary>H1 of the second look at 3f36a19a (the look's P1): a look at the file in mid-life while another program holds it stops none of the window's saves.</summary>
    [Fact]
    public void A_look_at_a_held_file_in_mid_life_stops_no_save()
    {
        using var temp = new TempFolder("axclaude-trust");
        var path = Path.Combine(temp.Path, "axClaude.json");
        new AppSettings().Save(path);
        var mine = AppSettings.Load(path, out _);
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Null(AppSettings.Saved(path));
        }

        Assert.NotNull(AppSettings.Saved(path));
        mine.AnnounceBell = !mine.AnnounceBell;
        mine.Save(path);
        Assert.Equal(mine.AnnounceBell, AppSettings.Saved(path)!.AnnounceBell);
    }

    /// <summary>
    /// M1 of the second look at 3f36a19a (the look's P3): a save that fails (R-63) keeps the window's trust changes not
    /// yet written, so the next take of the file's list does not trust a folder just forgotten.
    /// </summary>
    [Fact]
    public void Unsaved_trust_changes_survive_a_failed_save()
    {
        using var temp = new TempFolder("axclaude-trust");
        var path = Path.Combine(temp.Path, "axClaude.json");
        new AppSettings().Save(path);
        var mine = AppSettings.Load(path, out _);
        mine.ChangeTrust(@"C:\a", trust: true);
        mine.ChangeTrust(@"C:\b", trust: true);
        mine.Save(path);

        mine.ChangeTrust(@"C:\b", trust: false);
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.ThrowsAny<IOException>(() => mine.Save(path));
        }

        mine.TakeTrusted(AppSettings.Saved(path)?.TrustedFolders);
        Assert.False(FolderTrust.IsTrusted(mine.TrustedFolders, @"C:\b"));
        mine.Save(path);
        Assert.Equal([@"C:\a"], AppSettings.Saved(path)!.TrustedFolders);
    }

    /// <summary>
    /// H1 of the second look at 1efae85d (the look's probe A): a file held by another program at the window's load is
    /// not the window's; a background read of it later lifts nothing, gives no list to take, and the next save leaves
    /// the file whole (the claude path, the trusted folders, every setting).
    /// </summary>
    [Fact]
    public void A_file_not_read_at_the_load_is_never_written_after_a_background_read()
    {
        using var temp = new TempFolder("axclaude-trust");
        var path = Path.Combine(temp.Path, "axClaude.json");
        new AppSettings { TrustedFolders = [@"C:\keep"], SpeakToolCalls = true }.Save(path);
        var before = File.ReadAllBytes(path);
        AppSettings mine;
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            mine = AppSettings.Load(path, out var error);
            Assert.NotNull(error);
        }

        Assert.Null(AppSettings.Saved(path));
        Assert.Null(AppSettings.SavedStreamSessions(path));
        mine.ChangeTrust(@"C:\new", trust: true);
        mine.Save(path);
        Assert.Equal(before, File.ReadAllBytes(path));
    }
}
