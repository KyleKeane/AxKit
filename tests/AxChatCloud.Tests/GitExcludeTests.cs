using AxChatCloud.Core.Privacy;

namespace AxChatCloud.Tests;

public class GitExcludeTests
{
    private const string GitDefault = "# git ls-files --others --exclude-from=.git/info/exclude\n# *.[oa]\n";

    [Fact]
    public void On_adds_the_block_after_what_is_there_once()
    {
        var once = GitExclude.Apply(GitDefault, on: true);
        Assert.StartsWith(GitDefault, once);
        Assert.Contains("axClaude-*.vt\n", once);
        Assert.EndsWith(GitExclude.BlockEnd + "\n", once);
        Assert.Same(once, GitExclude.Apply(once, on: true));
    }

    /// <summary>A file written with Windows line endings keeps them (it was rewritten with Unix ones until 2026-10-23).</summary>
    [Fact]
    public void The_file_keeps_its_line_ending()
    {
        var windows = GitDefault.Replace("\n", "\r\n") + "secret.txt\r\n";
        var on = GitExclude.Apply(windows, on: true);
        Assert.DoesNotContain("\n", on.Replace("\r\n", string.Empty));
        Assert.EndsWith(GitExclude.BlockEnd + "\r\n", on);
        Assert.StartsWith(windows, on);
        var off = GitExclude.Apply(on, on: false);
        Assert.Equal(windows, off);
    }

    [Fact]
    public void Off_removes_the_block_and_keeps_the_rest()
    {
        var on = GitExclude.Apply(GitDefault + "secret.txt\n", on: true);
        var off = GitExclude.Apply(on, on: false);
        Assert.DoesNotContain("axClaude", off);
        Assert.Contains("secret.txt", off);
        Assert.Equal(off, GitExclude.Apply(off, on: false));
    }

    [Fact]
    public void Update_writes_into_the_repository_and_leaves_a_plain_folder_alone()
    {
        using var temp = new TempFolder("axchatcloud-exclude");
        var root = temp.Path;
        Assert.Null(GitExclude.Update(root, on: true));
        Directory.CreateDirectory(Path.Combine(root, ".git"));
        var path = GitExclude.Update(root, on: true);
        Assert.Equal(Path.Combine(root, ".git", "info", "exclude"), path);
        Assert.Contains("axClaude-*.txt", File.ReadAllText(path!));
        Assert.Null(GitExclude.Update(root, on: true));
        GitExclude.Update(root, on: false);
        Assert.DoesNotContain("axClaude", File.ReadAllText(path!));
    }

    [Fact]
    public void A_linked_worktree_writes_into_the_common_directory()
    {
        using var temp = new TempFolder("axchatcloud-exclude");
        var root = temp.Path;
        // What git worktree add leaves behind: a .git file in the worktree, and a commondir file in its gitdir.
        var repoGit = Path.Combine(root, "repo", ".git");
        var worktreeGit = Path.Combine(repoGit, "worktrees", "feature");
        var worktree = Path.Combine(root, "feature");
        Directory.CreateDirectory(worktreeGit);
        Directory.CreateDirectory(worktree);
        File.WriteAllText(Path.Combine(worktree, ".git"), $"gitdir: {worktreeGit}\n");
        File.WriteAllText(Path.Combine(worktreeGit, "commondir"), "../..\n");

        var path = GitExclude.Update(worktree, on: true);
        Assert.Equal(Path.Combine(repoGit, "info", "exclude"), path);
        Assert.Contains("axClaude-*.txt", File.ReadAllText(path!));
    }

    /// <summary>
    /// The default name of Export conversation (MainForm.Export.cs) and of an older console recording, matched as git
    /// matches them where it ignores case (<c>core.ignorecase</c>, Windows' default): the old patterns are written
    /// <c>axClaude-</c> and the names of before <c>axclaude-</c>. The export's name since the rename to axChatCloud
    /// (<c>axchatcloud-</c>) matches in its own case too.
    /// </summary>
    [Fact]
    public void A_file_the_app_offers_to_save_matches_a_pattern()
    {
        foreach (var name in new[] { "axclaude-myproject-20260925-1300.txt", "axclaude-20260925-1300.vt", "axclaude-20260925-1300.vt.chunks.txt" })
        {
            Assert.Contains(GitExclude.Patterns, pattern => System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, name, ignoreCase: true));
        }

        Assert.Contains(GitExclude.Patterns, pattern => System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, "axchatcloud-myproject-20261205-1300.txt", ignoreCase: false));
    }

    /// <summary>
    /// D34: a recording of Claude Code's stream under the name the window offers (ConsoleForm's Record raw stream with
    /// the app's name and extension, MainForm.Stream.cs) and its index match a pattern also where git tells capitals
    /// apart: the name of before, axclaude-, and the name since the rename, axchatcloud-.
    /// </summary>
    [Fact]
    public void A_recording_of_the_stream_and_its_index_match_a_pattern_in_their_own_case()
    {
        var before = AxKit.Core.Pty.StreamRecorder.OfferedName("axClaude", AxChatCloud.Core.Streaming.ClaudeCodeStream.RecordingExtension, new DateTime(2026, 12, 4, 13, 0, 0));
        Assert.Equal("axclaude-20261204-1300.jsonl", before);
        var recording = AxKit.Core.Pty.StreamRecorder.OfferedName(AxKit.Core.Dispatch.Of(AxKit.Core.Dispatch.AxChatCloud).Name, AxChatCloud.Core.Streaming.ClaudeCodeStream.RecordingExtension, new DateTime(2026, 12, 5, 13, 0, 0));
        Assert.Equal("axchatcloud-20261205-1300.jsonl", recording);
        foreach (var name in new[] { before, before + AxKit.Core.Pty.StreamRecorder.IndexEnd, recording, recording + AxKit.Core.Pty.StreamRecorder.IndexEnd })
        {
            Assert.Contains(GitExclude.Patterns, pattern => System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, name, ignoreCase: false));
        }

        foreach (var name in new[] { recording, recording + AxKit.Core.Pty.StreamRecorder.IndexEnd })
        {
            Assert.Contains(GitExclude.Patterns, pattern => System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, name, ignoreCase: false));
        }
    }

    /// <summary>
    /// The rename to axChatCloud (2026-12-05): the two marker lines keep their bytes, since users' repositories hold
    /// them and the block is found by them; the five patterns of before are kept, so that what a project saved under
    /// the old name stays out; the app's new name is matched too, a recording in its own case.
    /// </summary>
    [Fact]
    public void The_markers_keep_their_bytes_and_the_old_and_new_names_are_matched()
    {
        Assert.Equal("# axClaude: its recordings and saved conversations stay out of git (Options menu)", GitExclude.BlockStart);
        Assert.Equal("# end axClaude", GitExclude.BlockEnd);
        Assert.Equal(["axClaude-*.vt", "axClaude-*.vt.chunks.txt", "axClaude-*.txt", "axclaude-*.jsonl", "axclaude-*.jsonl.chunks.txt"], GitExclude.Patterns.Take(5));
        // In the case the window writes the name, so that it holds where git tells capitals apart (the second look, L13).
        Assert.Contains("axchatcloud-*.txt", GitExclude.Patterns);
        Assert.DoesNotContain("axChatCloud-*.txt", GitExclude.Patterns);

        var recording = AxKit.Core.Pty.StreamRecorder.OfferedName("axChatCloud", AxChatCloud.Core.Streaming.ClaudeCodeStream.RecordingExtension, new DateTime(2026, 12, 5, 9, 0, 0));
        Assert.Equal("axchatcloud-20261205-0900.jsonl", recording);
        foreach (var name in new[] { recording, recording + AxKit.Core.Pty.StreamRecorder.IndexEnd })
        {
            Assert.Contains(GitExclude.Patterns, pattern => System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, name, ignoreCase: false));
        }

        Assert.Contains(GitExclude.Patterns, pattern => System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, "axchatcloud-myproject-20261205-0900.txt", ignoreCase: false));
    }

    /// <summary>A block an earlier version wrote, with the five patterns of before, is found by its markers and written again whole, once; Off still removes it.</summary>
    [Fact]
    public void A_block_of_before_is_written_again_with_every_pattern()
    {
        var before = GitDefault + string.Join("\n", new[] { GitExclude.BlockStart }.Concat(GitExclude.Patterns.Take(5)).Append(GitExclude.BlockEnd)) + "\n";
        var now = GitExclude.Apply(before, on: true);
        Assert.NotEqual(before, now);
        Assert.StartsWith(GitDefault, now);
        Assert.Single(now.Split('\n'), line => line == GitExclude.BlockStart);
        Assert.Contains("axchatcloud-*.jsonl\n", now);
        Assert.Same(now, GitExclude.Apply(now, on: true));
        Assert.Equal(GitDefault, GitExclude.Apply(before, on: false));
    }
}
