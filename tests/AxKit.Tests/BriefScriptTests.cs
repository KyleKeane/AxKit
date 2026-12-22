using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The prompt an agent is started with (<c>tools/brief.ps1</c>), run by Windows PowerShell in a repository of the
/// test's own with a folder of briefs of its own: a builder's prompt names its brief, the pushed commit its worktree
/// stands on, the section of the rules and the plain form of a command, and says first which model starts it; a
/// brief that is not there or names no model, and a commit not pushed, give no prompt; a reader's prompt names the
/// worktree and the commit it started from and says that nothing is changed.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "assistant")]
public sealed class BriefScriptTests
{
    private const string Brief = "# Brief: a thing to build\n\nModel: Sonnet. Touches one file.\n\n## The report\n\nShort.\n";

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

    /// <summary>A repository whose one commit holds the script and its helper, with origin/main at that commit when <paramref name="pushed"/>.</summary>
    private static TempFolder Repository(bool pushed = true)
    {
        var repository = new TempFolder("brief-script");
        Assert.Equal(0, Git(repository.Path, "init", "-q", "-b", "main").ExitCode);
        Git(repository.Path, "config", "user.name", "test");
        Git(repository.Path, "config", "user.email", "test");
        Git(repository.Path, "config", "core.autocrlf", "false");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        repository.File("tools/brief.ps1", File.ReadAllText(Path.Combine(tools, "brief.ps1")));
        repository.File("tools/siblings.ps1", File.ReadAllText(Path.Combine(tools, "siblings.ps1")));
        Assert.Equal(0, Git(repository.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The first commit").ExitCode);
        if (pushed)
        {
            Assert.Equal(0, Git(repository.Path, "update-ref", "refs/remotes/origin/main", "HEAD").ExitCode);
        }

        return repository;
    }

    private static string Head(TempFolder repository) => Git(repository.Path, "rev-parse", "HEAD").Printed.Trim()[..8];

    private static ProcessResult Run(TempFolder repository, TempFolder briefs, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        var first = new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "brief.ps1") };
        foreach (var argument in first.Concat(arguments).Concat(["-Folder", briefs.Path]))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "brief.ps1 did not end");
        return result;
    }

    [Fact]
    public void A_builders_prompt_names_its_model_first_then_the_brief_the_pushed_commit_and_the_rules()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        briefs.File("brief-a-thing.md", Brief);

        var result = Run(repository, briefs, "a-thing");

        Assert.Equal(0, result.ExitCode);
        var lines = result.Printed.ReplaceLineEndings("\n").Split('\n');
        Assert.StartsWith("# For the Agent tool: a builder on the model sonnet, in a worktree of its own", lines[0], StringComparison.Ordinal);
        Assert.Equal(string.Empty, lines[1]);
        Assert.Contains(Path.Combine(briefs.Path, "brief-a-thing.md"), result.Printed, StringComparison.Ordinal);
        Assert.Contains($"Your worktree should stand on the commit {Head(repository)} of main", result.Printed, StringComparison.Ordinal);
        Assert.Contains("docs/axKit/working-process.md, section 3", result.Printed, StringComparison.Ordinal);
        Assert.Contains("is not tried again in any other form", result.Printed, StringComparison.Ordinal);
        Assert.Contains("the script alone in the command", result.Printed, StringComparison.Ordinal);
        Assert.Contains("never whole projects", result.Printed, StringComparison.Ordinal);
        Assert.Contains("run only the scripts you wrote or changed, each once, by its file", result.Printed, StringComparison.Ordinal);
        Assert.Contains("never a folder and never another app's scripts", result.Printed, StringComparison.Ordinal);
        Assert.Contains("Do not commit", result.Printed, StringComparison.Ordinal);
        Assert.Contains("search tests\\nvda-scripts for its words", result.Printed, StringComparison.Ordinal);
        Assert.Contains("names the test classes that read that file's source", result.Printed, StringComparison.Ordinal);

        // The name is taken with its "brief-" and its ".md" too.
        Assert.Equal(result.Printed, Run(repository, briefs, "brief-a-thing.md").Printed);
    }

    [Fact]
    public void No_prompt_without_the_brief_without_its_model_or_from_a_commit_not_pushed()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        briefs.File("brief-no-model.md", "# Brief: a thing\n\nThe model: any.\n");
        briefs.File("brief-a-thing.md", Brief);

        var missing = Run(repository, briefs, "not-written");
        Assert.Equal(2, missing.ExitCode);
        Assert.Contains("No brief of that name: brief-not-written.md", missing.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("You are a builder", missing.Printed, StringComparison.Ordinal);

        var unnamed = Run(repository, briefs, "no-model");
        Assert.Equal(2, unnamed.ExitCode);
        Assert.Contains("does not say its model", unnamed.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("You are a builder", unnamed.Printed, StringComparison.Ordinal);

        using var ahead = Repository(pushed: false);
        var unpushed = Run(ahead, briefs, "a-thing");
        Assert.Equal(1, unpushed.ExitCode);
        Assert.Contains("push first", unpushed.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("You are a builder", unpushed.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_readers_prompt_names_the_worktree_and_the_commit_it_started_from_and_changes_nothing()
    {
        using var repository = Repository();
        using var briefs = new TempFolder("brief-folder");
        briefs.File("brief-a-thing.md", Brief);
        var started = Head(repository);
        var worktree = Path.Combine(repository.Path, ".claude", "worktrees", "agent-one");
        Assert.Equal(0, Git(repository.Path, "worktree", "add", "-q", "-b", "worktree-agent-one", worktree).ExitCode);
        // The checkout goes on after the builder started: the reader still reads against the commit of the start.
        repository.File("later.txt", "later\n");
        Assert.Equal(0, Git(repository.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "A later commit").ExitCode);

        var result = Run(repository, briefs, "a-thing", "-Reader", "agent-one");

        Assert.Equal(0, result.ExitCode);
        Assert.StartsWith("# For the Agent tool: a second reader, without a worktree", result.Printed, StringComparison.Ordinal);
        Assert.Contains("You change nothing", result.Printed, StringComparison.Ordinal);
        Assert.Contains($"against the commit {started} it started from", result.Printed, StringComparison.Ordinal);
        Assert.Contains("agent-one", result.Printed, StringComparison.Ordinal);
        Assert.Contains("whether the work may come to main as it is", result.Printed, StringComparison.Ordinal);

        var unknown = Run(repository, briefs, "a-thing", "-Reader", "agent-none");
        Assert.Equal(2, unknown.ExitCode);
        Assert.Contains("No worktree of that name", unknown.Printed, StringComparison.Ordinal);
    }
}
