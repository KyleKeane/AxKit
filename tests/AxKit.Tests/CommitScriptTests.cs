using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The commit as one step (<c>tools/commit.ps1</c>, the root CLAUDE.md rule 7), run by Windows PowerShell in a
/// repository of the test's own with stand-ins for <c>test.ps1</c> and <c>tools/pages.ps1</c>: a body read from a
/// file reaches the message with every character it holds, the pages, the quick checks and the tests run in that
/// order before anything is staged, and a step that fails commits nothing and says which lines failed.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "git")]
public sealed class CommitScriptTests
{
    /// <summary>test.ps1's stand-in: it writes what it was asked into ran.txt (the classes named after it, when any are), and the project "broken" fails.</summary>
    private const string TestStandIn = """
        param([Parameter(Position = 0)][string]$Only = '', [switch]$All, [string[]]$Class = @())
        $asked = "test $Only $All"
        if ($Class.Count -gt 0) { $asked += ' ' + ($Class -join ',') }
        Add-Content -LiteralPath (Join-Path $PSScriptRoot 'ran.txt') -Value $asked
        if ($Only -eq 'broken') { 'Failed!  - Failed: 1, Passed: 2'; exit 1 }
        exit 0
        """;

    /// <summary>pages.ps1's stand-in: it writes its mode into ran.txt, and its check fails while stale.txt is there.</summary>
    private const string PagesStandIn = """
        param([switch]$Check)
        $root = Split-Path -Parent $PSScriptRoot
        Add-Content -LiteralPath (Join-Path $root 'ran.txt') -Value "pages $Check"
        if ($Check -and (Test-Path -LiteralPath (Join-Path $root 'stale.txt'))) { 'docs/page.md is stale'; exit 1 }
        exit 0
        """;

    /// <summary>item-of-commit.ps1's stand-in: asked with -Check alone, and it refuses while no-item.txt is there.</summary>
    private const string ItemStandIn = """
        param([Parameter(Position = 0)][string]$MessageFile, [switch]$Check)
        $root = Split-Path -Parent $PSScriptRoot
        if (-not $Check) { 'asked without -Check'; exit 1 }
        if (Test-Path -LiteralPath (Join-Path $root 'no-item.txt')) { Write-Host "Commit refused: no item's title holds '$(@(Get-Content -LiteralPath $MessageFile)[-1])'."; exit 1 }
        exit 0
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

    /// <summary>A repository with one commit, the script in its tools folder and the two stand-ins beside it; none of the three is committed.</summary>
    private static TempFolder Repository()
    {
        var repository = new TempFolder("commit-script");
        Assert.Equal(0, Git(repository.Path, "init", "-q").ExitCode);
        Git(repository.Path, "config", "user.name", "test");
        Git(repository.Path, "config", "user.email", "test");
        repository.File("a.txt", "plain\n");
        Git(repository.Path, "add", "a.txt");
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The first commit").ExitCode);
        repository.File("tools/commit.ps1", File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "commit.ps1")));
        repository.File("tools/pages.ps1", PagesStandIn);
        repository.File("tools/item-of-commit.ps1", ItemStandIn);
        repository.File("test.ps1", TestStandIn);
        repository.File("a.txt", "plain, and more\n");
        return repository;
    }

    private static ProcessResult Commit(TempFolder repository, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "commit.ps1"), "-Subject", "Say more", "-ItemNone", "upkeep", "-Paths", "a.txt" }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], TimeSpan.FromSeconds(120));
        Assert.False(result.TimedOut, "commit.ps1 did not end");
        return result;
    }

    private static string Commits(TempFolder repository) => Git(repository.Path, "rev-list", "--count", "HEAD").Printed.Trim();

    private static string[] Ran(TempFolder repository) =>
        File.Exists(Path.Combine(repository.Path, "ran.txt")) ? File.ReadAllLines(Path.Combine(repository.Path, "ran.txt")) : [];

    [Fact]
    public void A_body_from_a_file_reaches_the_message_with_every_character_it_holds()
    {
        using var repository = Repository();
        var body = "It said \"12 entries\" for $14 of C:\\work\\a.txt, and `this`.\nA second line, with 'single' quotes.";
        var file = repository.File("body.txt", body + "\n");

        var result = Commit(repository, "-BodyFile", file);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        var message = Git(repository.Path, "log", "-1", "--format=%B").Printed.ReplaceLineEndings("\n");
        Assert.StartsWith("Say more\n\n" + body + "\n\nItem: none, upkeep\n\nCo-Authored-By: ", message);
        Assert.Equal("2", Commits(repository));
        Assert.True(File.Exists(file), "the body's file is the caller's and stays");
        // What the working tree still holds is said in one line: here the stand-ins and the body's file.
        Assert.Contains("Not in this commit, ", result.Output);
    }

    [Fact]
    public void The_pages_the_quick_checks_and_the_tests_run_in_that_order_before_the_commit()
    {
        using var repository = Repository();

        var result = Commit(repository, "-Body", "Two projects.", "-Pages", "-Test", "one,two", "-Slow");

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Equal(["pages False", "pages True", "test one True", "test two True"], Ran(repository));
        Assert.Contains("Tests of one: ok", result.Output);
        Assert.Contains("Quick checks: ok", result.Output);
        Assert.Equal("2", Commits(repository));
    }

    [Fact]
    public void Every_project_is_asked_for_by_the_name_all()
    {
        using var repository = Repository();

        var result = Commit(repository, "-Test", "all");

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Equal(["test  False"], Ran(repository));
    }

    [Fact]
    public void The_items_words_are_asked_before_the_pages_and_the_tests()
    {
        using var repository = Repository();
        repository.File("no-item.txt", "none\n");

        var result = Commit(repository, "-Pages", "-Test", "one");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("The item's line: failed with exit code 1. Nothing committed.", result.Output);
        Assert.Contains("Commit refused: no item's title holds 'Item: none, upkeep'.", result.Output);
        Assert.Empty(Ran(repository));
        Assert.Equal("1", Commits(repository));
    }

    [Fact]
    public void The_classes_named_run_after_the_tests_each_in_the_project_that_declares_it()
    {
        using var repository = Repository();
        repository.File("tests/One.Tests/SlowThingTests.cs", "public sealed class SlowThingTests { }\n");
        repository.File("tests/Two.Tests/OtherScriptTests.cs", "public sealed class OtherScriptTests { }\n");
        // A class of the shared test code is no test project's: its folder does not end in .Tests.
        repository.File("tests/Shared/SlowThingHelper.cs", "public static class SlowThingHelper { }\n");

        var result = Commit(repository, "-Test", "one", "-Class", "SlowThing,OtherScript");

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Equal(["test one False", "test One False SlowThing", "test Two False OtherScript"], Ran(repository));
        Assert.Contains("Test classes of One: SlowThing: ok", result.Output);
        Assert.Equal("2", Commits(repository));
    }

    [Fact]
    public void A_class_no_test_project_declares_is_a_usage_error_before_any_test_runs()
    {
        using var repository = Repository();
        repository.File("tests/One.Tests/SlowThingTests.cs", "public sealed class SlowThingTests { }\n");

        var result = Commit(repository, "-Test", "one", "-Class", "Nowhere");

        Assert.Equal(2, result.ExitCode);
        Assert.Contains("No test class has 'Nowhere' in its name", result.Output);
        Assert.Empty(Ran(repository));
        Assert.Equal("1", Commits(repository));
    }

    [Fact]
    public void A_failing_test_commits_nothing_stages_nothing_and_says_the_failing_line()
    {
        using var repository = Repository();

        var result = Commit(repository, "-Test", "one,broken", "-Pages");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Tests of broken: failed with exit code 1. Nothing committed.", result.Output);
        Assert.Contains("Failed!  - Failed: 1, Passed: 2", result.Output);
        Assert.Equal(["pages False", "pages True", "test one False", "test broken False"], Ran(repository));
        Assert.Equal("1", Commits(repository));
        Assert.Equal(0, Git(repository.Path, "diff", "--cached", "--quiet").ExitCode);
    }

    [Fact]
    public void A_stale_page_commits_nothing_and_is_named()
    {
        using var repository = Repository();
        repository.File("stale.txt", "stale\n");

        var result = Commit(repository, "-Pages");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Quick checks: failed with exit code 1. Nothing committed.", result.Output);
        Assert.Contains("docs/page.md is stale", result.Output);
        Assert.Equal("1", Commits(repository));
    }

    [Fact]
    public void A_body_given_twice_and_a_file_that_is_not_there_are_usage_errors()
    {
        using var repository = Repository();

        var twice = Commit(repository, "-Body", "One.", "-BodyFile", repository.File("body.txt", "Two.\n"));
        var missing = Commit(repository, "-BodyFile", Path.Combine(repository.Path, "none.txt"));

        Assert.Equal(2, twice.ExitCode);
        Assert.Contains("Give the body once", twice.Output);
        Assert.Equal(2, missing.ExitCode);
        Assert.Equal("1", Commits(repository));
    }
}
