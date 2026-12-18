using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// A builder's work brought to the checkout (<c>tools/bring.ps1</c>), run by Windows PowerShell in a repository of
/// the test's own with a stand-in for the guard's table and a worktree made by <c>git worktree add</c>: what the
/// worktree changed arrives staged and not committed, a file the table keeps stays out and is named with its row,
/// a commit that holds one is brought not at all, and <c>-Look</c> changes nothing.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "git")]
public sealed class BringScriptTests
{
    /// <summary>The guard's table as a stand-in: an ask for everyone, a deny for a subagent and a deny for everyone.</summary>
    private const string GuardStandIn = """
        {
          "rows": [
            { "id": "T1", "tools": ["Edit", "Write"], "who": "everyone", "decision": "ask", "paths": ["{repo}/.github/**", "{repo}/tools/kept.ps1"] },
            { "id": "T2", "tools": ["Edit", "Write"], "who": "subagent", "decision": "deny", "paths": ["{repo}/NOTES.md", "{beside}/elsewhere/**"] },
            { "id": "T3", "tools": ["Edit", "Write"], "who": "everyone", "decision": "deny", "paths": ["**/*.pfx"] }
          ]
        }
        """;

    private static ProcessResult Git(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo("git");
        foreach (var argument in new[] { "-C", repository }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], TimeSpan.FromSeconds(60));
        Assert.False(result.TimedOut, $"git {string.Join(' ', arguments)} did not end");
        return result;
    }

    /// <summary>A repository whose first commit holds a.txt, d.txt, the script, its helper and the table; clean.</summary>
    private static TempFolder Repository()
    {
        var repository = new TempFolder("bring-script");
        Assert.Equal(0, Git(repository.Path, "init", "-q").ExitCode);
        Git(repository.Path, "config", "user.name", "test");
        Git(repository.Path, "config", "user.email", "test");
        Git(repository.Path, "config", "core.autocrlf", "false");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        repository.File("a.txt", "plain\n");
        repository.File("d.txt", "to be deleted\n");
        repository.File("tools/bring.ps1", File.ReadAllText(Path.Combine(tools, "bring.ps1")));
        repository.File("tools/ordinal.ps1", File.ReadAllText(Path.Combine(tools, "ordinal.ps1")));
        repository.File("tools/hooks/claude-guard.json", GuardStandIn);
        Assert.Equal(0, Git(repository.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The first commit").ExitCode);
        return repository;
    }

    /// <summary>A worktree of the repository on a branch of its own, in a folder made for it; the folder is the first part.</summary>
    private static (TempFolder Folder, string Path) Worktree(TempFolder repository, string branch = "builder")
    {
        var folder = new TempFolder("bring-worktree");
        var path = System.IO.Path.Combine(folder.Path, branch);
        Assert.Equal(0, Git(repository.Path, "worktree", "add", "-q", "-b", branch, path).ExitCode);
        return (folder, path);
    }

    private static ProcessResult Bring(TempFolder repository, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "bring.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], TimeSpan.FromSeconds(120));
        Assert.False(result.TimedOut, "bring.ps1 did not end");
        return result;
    }

    private static string Status(string folder) => Git(folder, "-c", "core.quotepath=false", "status", "--porcelain", "--untracked-files=all").Printed.ReplaceLineEndings("\n");

    private static string Commits(string folder) => Git(folder, "rev-list", "--count", "HEAD").Printed.Trim();

    private static void Write(string folder, string name, string text)
    {
        var path = Path.Combine(folder, name.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    [Fact]
    public void Changed_new_and_deleted_files_arrive_staged_and_the_worktree_commits_them_with_the_item_line()
    {
        using var repository = Repository();
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "a.txt", "plain, and more\n");
        Write(worktree, "n.txt", "new\n");
        File.Delete(Path.Combine(worktree, "d.txt"));

        var result = Bring(repository, worktree, "-Item", "the page of what a change touches");

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Equal("M  a.txt\nD  d.txt\nA  n.txt\n", Status(repository.Path));
        Assert.Equal("1", Commits(repository.Path));
        Assert.Equal("2", Commits(worktree));
        var message = Git(worktree, "log", "-1", "--format=%B").Printed.ReplaceLineEndings("\n");
        Assert.StartsWith("axKit: a builder's work as it stood (builder)\n\nItem: the page of what a change touches\n", message);
        Assert.Contains("Brought from builder: 3 path(s), staged and not committed here.", result.Output);
        Assert.Contains("Next: .\\tools\\touches.ps1 -Changed", result.Output);
        Assert.DoesNotContain("Left out", result.Output);
    }

    [Fact]
    public void Without_an_item_the_commit_says_none_and_the_worktree_may_be_named_by_its_folder()
    {
        using var repository = Repository();
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "n.txt", "new\n");

        var result = Bring(repository, worktree);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains("Item: none, a builder's work on its way to the checkout", Git(worktree, "log", "-1", "--format=%B").Printed);
    }

    [Fact]
    public void A_kept_file_stays_out_and_is_named_with_its_row_while_the_others_arrive()
    {
        using var repository = Repository();
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, ".github/x/y.yml", "on: push\n");
        Write(worktree, "NOTES.md", "notes\n");
        Write(worktree, "deep/in/a.pfx", "key\n");
        Write(worktree, "ok.txt", "fine\n");

        var result = Bring(repository, worktree);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Equal("A  ok.txt\n", Status(repository.Path));
        Assert.Contains("Brought from builder: 1 path(s)", result.Output);
        Assert.Contains("Left out, the maintainer's (T1): .github/x/y.yml", result.Output);
        Assert.Contains("Left out, the coordinator's own (T2): NOTES.md", result.Output);
        Assert.Contains("Left out, the maintainer's (T3): deep/in/a.pfx", result.Output);
        Assert.Contains("Read each with: git -C ", result.Output);
        // The kept files are still in the worktree, as the builder left them, and not in its commit.
        Assert.True(File.Exists(Path.Combine(worktree, "NOTES.md")));
        Assert.Equal("ok.txt\n", Git(worktree, "show", "--name-only", "--format=", "HEAD").Printed.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void A_commit_of_the_worktree_that_holds_a_kept_file_brings_nothing()
    {
        using var repository = Repository();
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "NOTES.md", "notes\n");
        Write(worktree, "ok.txt", "fine\n");
        Git(worktree, "add", "-A");
        Assert.Equal(0, Git(worktree, "commit", "-q", "-m", "A builder's own commit").ExitCode);

        var result = Bring(repository, worktree);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("A commit of the worktree holds a kept file: NOTES.md (T2)", result.Output);
        Assert.Equal("", Status(repository.Path));
    }

    [Fact]
    public void A_checkout_with_a_change_of_its_own_brings_nothing()
    {
        using var repository = Repository();
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "n.txt", "new\n");
        Write(repository.Path, "a.txt", "changed here\n");

        var result = Bring(repository, worktree);

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Nothing brought: this checkout holds 1 change(s) of its own. Commit them first.", result.Output);
        Assert.Equal(" M a.txt\n", Status(repository.Path));
        Assert.Equal("1", Commits(worktree));
    }

    [Fact]
    public void Look_says_what_would_be_and_changes_neither_side()
    {
        using var repository = Repository();
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "n.txt", "new\n");
        Write(worktree, "NOTES.md", "notes\n");
        // A change of the checkout's own does not stop a look.
        Write(repository.Path, "a.txt", "changed here\n");
        var before = (Status(repository.Path), Status(worktree), Commits(worktree));

        var result = Bring(repository, worktree, "-Look");

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        var first = result.Printed.ReplaceLineEndings("\n").Split('\n')[0];
        Assert.Contains("would be", first);
        Assert.Contains("Left out, the coordinator's own (T2): NOTES.md", result.Output);
        Assert.Equal(before, (Status(repository.Path), Status(worktree), Commits(worktree)));
    }

    [Fact]
    public void A_name_that_is_no_worktree_and_a_table_that_cannot_be_read_are_usage_errors()
    {
        using var repository = Repository();
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "n.txt", "new\n");

        var nobody = Bring(repository, "no-such-worktree");
        var itself = Bring(repository, repository.Path);
        var elsewhere = Bring(repository, folder.Path);
        Write(repository.Path, "tools/hooks/claude-guard.json", "{ not json");
        var broken = Bring(repository, worktree, "-Look");
        Write(repository.Path, "tools/hooks/claude-guard.json", "{ \"rows\": [ { \"id\": \"X\", \"tools\": [\"Bash\"], \"who\": \"everyone\", \"decision\": \"deny\" } ] }");
        var empty = Bring(repository, worktree, "-Look");

        Assert.Equal(2, nobody.ExitCode);
        Assert.Contains("is no worktree of this checkout", nobody.Output);
        Assert.Equal(2, itself.ExitCode);
        Assert.Contains("is no worktree of this checkout", itself.Output);
        Assert.Equal(2, elsewhere.ExitCode);
        Assert.Equal(2, broken.ExitCode);
        Assert.Contains("cannot be read", broken.Output);
        Assert.Equal(2, empty.ExitCode);
    }

    [Fact]
    public void The_patterns_keep_what_they_name_and_pass_over_what_they_only_resemble()
    {
        using var repository = Repository();
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, ".github/workflows/sub/x.yml", "on: push\n");
        Write(worktree, "tools/kept.ps1", "kept\n");
        Write(worktree, "tools/kept.ps1.txt", "not kept\n");
        Write(worktree, "a.pfx", "key\n");
        Write(worktree, "x/NOTES.md", "not the top one\n");

        var result = Bring(repository, worktree, "-Look");

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains("From builder, 2 path(s) would be brought", result.Output);
        Assert.Contains("Left out, the maintainer's (T1): .github/workflows/sub/x.yml", result.Output);
        Assert.Contains("Left out, the maintainer's (T1): tools/kept.ps1", (result.Output ?? string.Empty).ReplaceLineEndings("\n").Split('\n').Select(text => text.TrimEnd()));
        Assert.Contains("Left out, the maintainer's (T3): a.pfx", result.Output);
        Assert.DoesNotContain("Left out, the maintainer's (T1): tools/kept.ps1.txt", result.Output);
        Assert.DoesNotContain("NOTES.md", result.Output);
    }

    [Fact]
    public void A_folder_written_in_capitals_is_kept_all_the_same()
    {
        using var repository = Repository();
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, ".GITHUB/only/q.yml", "on: push\n");

        var result = Bring(repository, worktree, "-Look");

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains("Nothing would be brought from builder.", result.Output);
        Assert.Contains("Left out, the maintainer's (T1): .GITHUB/only/q.yml", result.Output);
    }
}
