using AxChatCloud.Core.Privacy;

namespace AxChatCloud.Tests;

/// <summary>
/// Security rule SR-115 (docs/axKit/security.json; docs/axChatCloud/SPEC.md D34): axChatCloud's git exclude follows a
/// .git file only to a folder on a drive of this computer, and the common folder a linked worktree's commondir names
/// as well; a share or a mapped drive is never read or written, since reading there would make Windows sign in to
/// someone else's server with the user's account. The refusal goes by the path's form before the folder is looked at
/// (<c>AxKit.Core/LocalPaths.IsLocal</c>: a path that starts with two backslashes, as a share's does, is not on this
/// computer). The tests name the folder in Windows' extended form, <c>\\?\C:\...</c>, which starts the same way and
/// reaches a folder of the test's own without the network: a check that looked at the folder first would follow it,
/// and write the exclude file there, where the rule writes nothing.
/// </summary>
[Trait("Holds", "trust")]
public sealed class GitExcludeStaysOnThisComputerTests
{
    /// <summary>The folder in a form that starts with two backslashes, as a share's path does, on this computer still.</summary>
    private static string AsShareIsWritten(string folder) => @"\\?\" + folder;

    [Fact]
    public void A_git_file_that_names_a_folder_written_as_a_share_is_not_followed()
    {
        using var temp = new TempFolder("axchatcloud-exclude-share");
        var elsewhere = Path.Combine(temp.Path, "elsewhere");
        var project = Path.Combine(temp.Path, "project");
        Directory.CreateDirectory(elsewhere);
        Directory.CreateDirectory(project);
        File.WriteAllText(Path.Combine(project, ".git"), $"gitdir: {AsShareIsWritten(elsewhere)}\n");

        Assert.Null(GitExclude.Update(project, on: true));
        Assert.False(Directory.Exists(Path.Combine(elsewhere, "info")));

        // The same folder named as a folder of this computer is followed: the refusal is the path's form alone.
        File.WriteAllText(Path.Combine(project, ".git"), $"gitdir: {elsewhere}\n");
        Assert.Equal(Path.Combine(elsewhere, "info", "exclude"), GitExclude.Update(project, on: true));
    }

    [Fact]
    public void A_linked_worktrees_common_folder_written_as_a_share_is_not_followed()
    {
        using var temp = new TempFolder("axchatcloud-exclude-share");
        var repoGit = Path.Combine(temp.Path, "repo", ".git");
        var worktreeGit = Path.Combine(repoGit, "worktrees", "feature");
        var worktree = Path.Combine(temp.Path, "feature");
        Directory.CreateDirectory(worktreeGit);
        Directory.CreateDirectory(worktree);
        File.WriteAllText(Path.Combine(worktree, ".git"), $"gitdir: {worktreeGit}\n");
        File.WriteAllText(Path.Combine(worktreeGit, "commondir"), AsShareIsWritten(repoGit) + "\n");

        Assert.Null(GitExclude.Update(worktree, on: true));
        Assert.False(Directory.Exists(Path.Combine(repoGit, "info")));
        Assert.False(Directory.Exists(Path.Combine(worktreeGit, "info")));
    }
}
