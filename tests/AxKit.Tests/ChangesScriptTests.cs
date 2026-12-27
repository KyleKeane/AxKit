using System.Diagnostics;
using System.Text.Json;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// What a contributor without a shell sees of its own changes (<c>tools/changes.ps1</c>), run by Windows PowerShell on a
/// stand-in repository: one line a changed file since the base, committed or not, untracked ones among them, with its
/// state and its lines; one file's diff; nothing of the repository written by a run.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "shared-tool")]
public sealed class ChangesScriptTests
{
    private static ProcessResult Git(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo("git");
        foreach (var argument in new[] { "-C", repository }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"git {string.Join(' ', arguments)} did not end");
        return result;
    }

    private static ProcessResult Run(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "changes.ps1"), "-Repository", repository }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "changes.ps1 did not end");
        return result;
    }

    private static void Write(string repository, string name, string text) =>
        File.WriteAllText(Path.Combine(repository, name), text.Replace("\r\n", "\n", StringComparison.Ordinal));

    private static string[] LinesOf(ProcessResult result) =>
        result.Printed.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');

    /// <summary>
    /// A repository whose main holds the base; its branch "builder" has one committed change (edit.txt, a file renamed)
    /// and, uncommitted, a deleted file, an added one staged and an untracked one. Returns the second commit's name.
    /// </summary>
    private static (string Repository, string FirstCommit, string SecondCommit) Make(TempFolder folder)
    {
        var repository = Path.Combine(folder.Path, "repository");
        Directory.CreateDirectory(repository);
        Assert.Equal(0, Git(repository, "init", "-q", "-b", "main").ExitCode);
        Git(repository, "config", "user.name", "test");
        Git(repository, "config", "user.email", "test");
        Git(repository, "config", "core.autocrlf", "false");
        Write(repository, "keep.txt", "one\ntwo\n");
        Write(repository, "edit.txt", "a\nb\nc\n");
        Write(repository, "gone.txt", "x\ny\n");
        Write(repository, "name.txt", "same\ncontent\nhere\n");
        Assert.Equal(0, Git(repository, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository, "commit", "-q", "-m", "The base").ExitCode);
        var first = Git(repository, "rev-parse", "HEAD").Printed.Trim();
        Assert.Equal(0, Git(repository, "checkout", "-q", "-b", "builder").ExitCode);
        Write(repository, "edit.txt", "a\nB\nc\nd\n");
        Assert.Equal(0, Git(repository, "mv", "name.txt", "renamed.txt").ExitCode);
        Assert.Equal(0, Git(repository, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository, "commit", "-q", "-m", "A change").ExitCode);
        var second = Git(repository, "rev-parse", "HEAD").Printed.Trim();
        File.Delete(Path.Combine(repository, "gone.txt"));
        Write(repository, "added.txt", "q\n");
        Assert.Equal(0, Git(repository, "add", "added.txt").ExitCode);
        Write(repository, "new.txt", "1\n2\n3\n");
        return (repository, first, second);
    }

    [Fact]
    public void Each_changed_file_is_one_line_with_its_state_and_its_lines_committed_or_not_untracked_included()
    {
        using var temp = new TempFolder("changes-script");
        var (repository, _, _) = Make(temp);

        var result = Run(repository);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(
            ["added +1 -0 added.txt", "changed +2 -1 edit.txt", "deleted +0 -2 gone.txt", "added +3 -0 new.txt", "renamed +0 -0 name.txt -> renamed.txt"],
            LinesOf(result));
        Assert.DoesNotContain("keep.txt", result.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void The_base_of_a_unit_file_is_the_base_of_the_list_and_a_base_that_is_no_commit_is_passed_over()
    {
        using var temp = new TempFolder("changes-script");
        var (repository, _, second) = Make(temp);
        var unit = temp.File("u.json", JsonSerializer.Serialize(new Dictionary<string, string> { ["unit"] = "u", ["base"] = second }));
        var passed = temp.File("v.json", JsonSerializer.Serialize(new Dictionary<string, string> { ["unit"] = "v", ["base"] = "0123456789abcdef0123456789abcdef01234567" }));

        var fromSecond = LinesOf(Run(repository, "-Unit", unit));
        var fallback = LinesOf(Run(repository, "-Unit", passed));

        Assert.Equal(["added +1 -0 added.txt", "deleted +0 -2 gone.txt", "added +3 -0 new.txt"], fromSecond);
        Assert.Contains("changed +2 -1 edit.txt", fallback);
    }

    [Fact]
    public void A_diff_gives_one_files_lines_an_untracked_file_whole_and_a_file_without_change_says_so()
    {
        using var temp = new TempFolder("changes-script");
        var (repository, _, _) = Make(temp);

        var edit = Run(repository, "-Diff", "edit.txt");
        var untracked = Run(repository, "-Diff", "new.txt");
        var same = Run(repository, "-Diff", "keep.txt");

        Assert.Equal(0, edit.ExitCode);
        Assert.Contains("-b", LinesOf(edit));
        Assert.Contains("+B", LinesOf(edit));
        Assert.Contains("+d", LinesOf(edit));
        Assert.DoesNotContain("keep.txt", edit.Printed, StringComparison.Ordinal);
        Assert.Contains("+1", LinesOf(untracked));
        Assert.Contains("+3", LinesOf(untracked));
        Assert.Equal(["keep.txt has no change since the base."], LinesOf(same));
        Assert.NotEqual(0, Run(repository, "-Diff", "../outside.txt").ExitCode);
    }

    [Fact]
    public void A_run_writes_nothing_to_the_repository_its_files_its_index_or_its_head()
    {
        using var temp = new TempFolder("changes-script");
        var (repository, _, _) = Make(temp);
        var before = Snapshot(repository);

        Assert.Equal(0, Run(repository).ExitCode);
        Assert.Equal(0, Run(repository, "-Diff", "edit.txt").ExitCode);
        Assert.Equal(0, Run(repository, "-Diff", "new.txt").ExitCode);

        Assert.Equal(before, Snapshot(repository));
    }

    private static string Snapshot(string repository)
    {
        var index = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(repository, ".git", "index"))));
        var files = string.Join("|", Directory.GetFiles(repository, "*", SearchOption.TopDirectoryOnly)
            .OrderBy(path => path, StringComparer.Ordinal)
            .Select(path => Path.GetFileName(path) + ":" + File.ReadAllText(path)));
        return string.Join("\n", index, Git(repository, "rev-parse", "HEAD").Printed.Trim(), Git(repository, "--no-optional-locks", "status", "--porcelain").Printed, files);
    }
}
