using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The commit as one step (<c>tools/commit.ps1</c>, the root CLAUDE.md rule 7), run by Windows PowerShell in a
/// repository of the test's own with stand-ins for <c>test.ps1</c> and <c>tools/pages.ps1</c>: a body read from a
/// file reaches the message with every character it holds, the pages, the quick checks and the tests run in that
/// order before anything is staged, and a step that fails commits nothing and says which lines failed. What the
/// change owes is asked by the script (a stand-in for <c>tools/touches.ps1</c>): documents alone run axKit's tests,
/// a test project the files owe is named or left out with its reason, a change at a security rule or an outside
/// call names its second reader.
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

    /// <summary>touches.ps1's stand-in: asked with the commit's files, it prints the lines of owes.txt when that file is there, as the real page names a test project ("  tests\Two.Tests").</summary>
    private const string TouchesStandIn = """
        param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Target = @(), [switch]$Changed)
        $root = Split-Path -Parent $PSScriptRoot
        if ($Changed -or $Target.Count -eq 0) { 'asked without the files of the commit'; exit 1 }
        $owes = Join-Path $root 'owes.txt'
        'Tests to run:'
        if (Test-Path -LiteralPath $owes) { Get-Content -LiteralPath $owes }
        exit 0
        """;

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
        repository.File("tools/touches.ps1", TouchesStandIn);
        repository.File("test.ps1", TestStandIn);
        // The test projects the tests name, each a folder as commit.ps1 asks before anything runs (P1).
        foreach (var project in new[] { "One", "Two", "Broken" })
        {
            repository.File($"tests/{project}.Tests/.keep", string.Empty);
        }

        repository.File("a.txt", "plain, and more\n");
        return repository;
    }

    private static ProcessResult Commit(TempFolder repository, params string[] arguments) => CommitOf(repository, "a.txt", arguments);

    /// <summary>The commit of one path of the repository, with the subject and the item line every test gives.</summary>
    private static ProcessResult CommitOf(TempFolder repository, string path, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "commit.ps1"), "-Subject", "Say more", "-ItemNone", "upkeep", "-Paths", path, "-By", "Claude Test 1.0" }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "commit.ps1 did not end");
        return result;
    }

    private static string Commits(TempFolder repository) => Git(repository.Path, "rev-list", "--count", "HEAD").Printed.Trim();

    private static string[] Ran(TempFolder repository) =>
        File.Exists(Path.Combine(repository.Path, "ran.txt")) ? File.ReadAllLines(Path.Combine(repository.Path, "ran.txt")) : [];

    /// <summary>A commit that does not name the model that wrote it is refused before anything is staged: a default
    /// model's name signed commits of a session on another model twice.</summary>
    [Fact]
    public void A_commit_without_its_model_is_refused()
    {
        using var repository = Repository();
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "commit.ps1"), "-Subject", "Say more", "-ItemNone", "upkeep", "-Paths", "a.txt" })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);

        Assert.False(result.TimedOut, "commit.ps1 did not end");
        Assert.Equal(2, result.ExitCode);
        Assert.Contains("-By 'Claude <model>'", result.Output);
        Assert.Equal("1", Commits(repository));
    }

    [Fact]
    public void A_body_from_a_file_reaches_the_message_with_every_character_it_holds()
    {
        using var repository = Repository();
        var body = "It said \"12 entries\" for $14 of C:\\work\\a.txt, and `this`.\nA second line, with 'single' quotes.";
        var file = repository.File("body.txt", body + "\n");

        var result = Commit(repository, "-BodyFile", file);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        var message = Git(repository.Path, "log", "-1", "--format=%B").Printed.ReplaceLineEndings("\n");
        Assert.StartsWith("Say more\n\n" + body + "\n\nItem: none, upkeep\n\nCo-Authored-By: Claude Test 1.0 <noreply", message);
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
        // axKit's tests run first whenever tests run: they read the whole repository, and the long run waits for them.
        Assert.Equal(["pages False", "pages True", "test axKit True", "test one True", "test two True"], Ran(repository));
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
        Assert.Equal(["test axKit False", "test  False"], Ran(repository));
    }

    [Fact]
    public void A_commit_of_documents_alone_runs_the_tests_of_axKit()
    {
        using var repository = Repository();
        repository.File("docs/page.md", "A page.\n");
        repository.File("notes.md", "Notes.\n");

        // Under docs, or a .md file anywhere: with no -Test and no -Class, the tests of axKit run by themselves.
        var page = CommitOf(repository, "docs/page.md");
        var notes = CommitOf(repository, "notes.md");
        // A path that is no document asks for nothing by itself.
        var plain = Commit(repository);

        Assert.True(page.ExitCode == 0, page.Output + page.Error);
        Assert.Contains("Documents alone: the tests of axKit run", page.Output);
        Assert.True(notes.ExitCode == 0, notes.Output + notes.Error);
        Assert.True(plain.ExitCode == 0, plain.Output + plain.Error);
        Assert.DoesNotContain("Documents alone", plain.Output);
        Assert.Equal(["test axKit False", "test axKit False"], Ran(repository));
        Assert.Equal("4", Commits(repository));
    }

    [Fact]
    public void A_test_project_the_files_owe_is_named_in_Test_or_left_out_with_its_reason_in_the_message()
    {
        using var repository = Repository();
        repository.File("owes.txt", "  tests\\One.Tests\n  tests\\Two.Tests\n  .\\test.ps1 one\n");

        var refused = Commit(repository, "-Test", "one");

        Assert.Equal(2, refused.ExitCode);
        Assert.Contains("The change owes the tests of 1 project(s) that -Test does not name: Two", refused.Output);
        Assert.Empty(Ran(repository));
        Assert.Equal("1", Commits(repository));

        var leftOut = Commit(repository, "-Test", "one", "-TestsLeftOut", "its window is not touched");

        Assert.True(leftOut.ExitCode == 0, leftOut.Output + leftOut.Error);
        Assert.Equal(["test axKit False", "test one False"], Ran(repository));
        var message = Git(repository.Path, "log", "-1", "--format=%B").Printed.ReplaceLineEndings("\n");
        Assert.Contains("\n\nItem: none, upkeep\nTests left out: Two: its window is not touched\n\nCo-Authored-By: ", message);
    }

    [Fact]
    public void Every_project_named_or_the_name_all_owes_nothing_more()
    {
        using var repository = Repository();
        repository.File("owes.txt", "  tests\\One.Tests\n  tests\\Two.Tests\n");

        var named = Commit(repository, "-Test", "One,two");

        Assert.True(named.ExitCode == 0, named.Output + named.Error);
        Assert.DoesNotContain("Tests left out", Git(repository.Path, "log", "-1", "--format=%B").Printed);

        repository.File("a.txt", "plain, and more, and more\n");
        var all = Commit(repository, "-Test", "all");

        Assert.True(all.ExitCode == 0, all.Output + all.Error);
        Assert.Equal("3", Commits(repository));
    }

    [Fact]
    public void A_change_of_the_apps_code_without_a_changelog_line_says_why()
    {
        using var repository = Repository();
        repository.File("src/App/App.cs", "class App { }\n");

        var refused = CommitOf(repository, "src/App/App.cs");

        Assert.Equal(2, refused.ExitCode);
        Assert.Contains("file(s) of the apps' code and not in CHANGELOG.md; the first: src/App/App.cs", refused.Output);
        Assert.Contains("give -NoChangelog", refused.Output);
        Assert.Equal("1", Commits(repository));

        var said = CommitOf(repository, "src/App/App.cs", "-NoChangelog", "a class nobody meets yet");

        Assert.True(said.ExitCode == 0, said.Output + said.Error);
        var message = Git(repository.Path, "log", "-1", "--format=%B").Printed.ReplaceLineEndings("\n");
        Assert.Contains("\n\nItem: none, upkeep\nNo changelog line: a class nobody meets yet\n\nCo-Authored-By: ", message);

        // The notes beside the code are no code, and a commit that holds the changelog owes no reason.
        repository.File("src/App/CLAUDE.md", "# Notes\n");
        var notes = CommitOf(repository, "src/App/CLAUDE.md");
        Assert.True(notes.ExitCode == 0, notes.Output + notes.Error);

        // -All takes every file of the folder: the stand-in tools are committed first, so that it meets the two files alone.
        Git(repository.Path, "add", "tools", "test.ps1");
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The tools", "--", "tools", "test.ps1").ExitCode);
        repository.File("src/App/App.cs", "class App { int more; }\n");
        repository.File("CHANGELOG.md", "- App: more.\n");
        var both = CommitOf(repository, "src/App/App.cs", "-All");
        Assert.True(both.ExitCode == 0, both.Output + both.Error);
        Assert.DoesNotContain("No changelog line", Git(repository.Path, "log", "-1", "--format=%B").Printed);
    }

    [Fact]
    public void A_change_at_a_security_rule_or_an_outside_call_names_its_second_reader()
    {
        using var repository = Repository();
        // The marker stands two lines from the changed line: the lines around a change count, as its header says.
        repository.File("a.txt", "plain, and more\nbetween\n// Outside call, network, a server:\ncall\n");
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The call", "--", "a.txt").ExitCode);
        repository.File("a.txt", "plain, changed\nbetween\n// Outside call, network, a server:\ncall\n");

        var refused = Commit(repository);

        Assert.Equal(2, refused.ExitCode);
        Assert.Contains("that hold a security rule or an outside call", refused.Output);
        Assert.Contains("Give -SecondReader", refused.Output);
        Assert.Equal("2", Commits(repository));

        var read = Commit(repository, "-SecondReader", "a read-only reader on the diff");

        Assert.True(read.ExitCode == 0, read.Output + read.Error);
        var message = Git(repository.Path, "log", "-1", "--format=%B").Printed.ReplaceLineEndings("\n");
        Assert.Contains("\n\nItem: none, upkeep\nSecond reader: a read-only reader on the diff\n\nCo-Authored-By: ", message);

        // A new file that holds a rule anywhere asks the same; a change far from the marker does not.
        repository.File("rule.txt", "one\n// Security rule SR-7: nothing leaves.\n");
        var fresh = CommitOf(repository, "rule.txt");
        Assert.Equal(2, fresh.ExitCode);
        Assert.Contains("new file rule.txt", fresh.Output);

        repository.File("a.txt", "plain, changed\nbetween\n// Outside call, network, a server:\ncall\n1\n2\n3\n4\n5\nfar\n");
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "Longer", "--", "a.txt").ExitCode);
        repository.File("a.txt", "plain, changed\nbetween\n// Outside call, network, a server:\ncall\n1\n2\n3\n4\n5\nfar, changed\n");
        var far = Commit(repository);
        Assert.True(far.ExitCode == 0, far.Output + far.Error);
        Assert.DoesNotContain("Second reader", Git(repository.Path, "log", "-1", "--format=%B").Printed);
    }

    [Fact]
    public void Words_that_only_name_the_marker_ask_no_second_reader()
    {
        using var repository = Repository();
        // Neither line is the comment itself: one is not in its case, the other is no comment. Each stands within
        // two lines of the change.
        repository.File("words.txt", "first\n// outside call, network: in words\nthe Security rule SR-3: in words\nlast\n");
        Git(repository.Path, "add", "words.txt");
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The words", "--", "words.txt").ExitCode);
        repository.File("words.txt", "first, changed\n// outside call, network: in words\nthe Security rule SR-3: in words\nlast\n");

        var result = CommitOf(repository, "words.txt");

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.DoesNotContain("that hold a security rule or an outside call", result.Output);
        Assert.DoesNotContain("Second reader", Git(repository.Path, "log", "-1", "--format=%B").Printed);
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
        Assert.Equal(["test axKit False", "test one False", "test One False SlowThing", "test Two False OtherScript"], Ran(repository));
        Assert.Contains("Test classes of One: SlowThing: ok", result.Output);
        Assert.Equal("2", Commits(repository));
    }

    /// <summary>
    /// 2026-12-26: -Test axKit -Class FrictionsScriptTests ran the project without its slow set, and two slow classes the
    /// change owed (ReleaseStepsScriptTests) went red on main. The classes touches.ps1 names for the commit's files, on
    /// its lines ".\test.ps1 &lt;project&gt; -Class &lt;classes&gt;", run after -Class's, each in its project and once;
    /// with -Slow, those of a project -Test names run with its slow set and are not run again.
    /// </summary>
    [Fact]
    public void The_classes_touches_names_for_the_files_run_after_the_classes_named_and_not_again_with_the_slow_set()
    {
        using var repository = Repository();
        repository.File("tests/One.Tests/SlowThingTests.cs", "public sealed class SlowThingTests { }\n");
        repository.File("owes.txt", "  tests\\One.Tests\n  class SlowThingTests (One.Tests)\n  .\\test.ps1 One -Class SlowThingTests, OtherSlowTests\n  .\\test.ps1 Two -Class NamingTests\n");

        var result = Commit(repository, "-Test", "one", "-Class", "SlowThing");

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Equal(["test axKit False", "test one False", "test One False SlowThing", "test One False SlowThingTests,OtherSlowTests", "test Two False NamingTests"], Ran(repository));
        Assert.Contains("Test classes the change owes, of One: SlowThingTests, OtherSlowTests: ok", result.Output);
        Assert.Equal("2", Commits(repository));

        repository.File("a.txt", "plain, and more, and more\n");
        var slow = Commit(repository, "-Test", "one", "-Slow");

        Assert.True(slow.ExitCode == 0, slow.Output + slow.Error);
        Assert.Equal(["test axKit True", "test one True", "test Two False NamingTests"], Ran(repository)[5..]);
        Assert.DoesNotContain("test One True SlowThingTests,OtherSlowTests", Ran(repository));
        Assert.Equal("3", Commits(repository));
    }

    /// <summary>
    /// 2027-01-02: a commit of documents ran thirteen slow classes for 27 minutes, since each names a document that had
    /// changed. Documents and contract tables owe no class here; the same lines still run for a script of the same commit.
    /// </summary>
    [Fact]
    public void Documents_and_contract_tables_owe_no_slow_class_and_a_script_beside_them_does()
    {
        using var repository = Repository();
        repository.File("tests/One.Tests/SlowThingTests.cs", "public sealed class SlowThingTests { }\n");
        repository.File("owes.txt", "  .\\test.ps1 One -Class SlowThingTests\n");
        repository.File("spec/page.json", "{}\n");

        var page = CommitOf(repository, "spec/page.json", "-Test", "one");

        Assert.True(page.ExitCode == 0, page.Output + page.Error);
        Assert.Equal(["test axKit False", "test one False"], Ran(repository));

        var script = Commit(repository, "-Test", "one");

        Assert.True(script.ExitCode == 0, script.Output + script.Error);
        Assert.Contains("test One False SlowThingTests", Ran(repository));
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

    /// <summary>P1 of 2026-12-24: on 2026-12-23 -Test axDown, whose tests are axKit's, failed only after the other
    /// projects' tests had run. A name with no test project is refused before any step; its counterexample, a name
    /// whose project is there, passes the same check.</summary>
    [Fact]
    public void A_test_name_with_no_test_project_is_refused_before_any_step_and_one_with_its_project_passes()
    {
        using var repository = Repository();

        var refused = Commit(repository, "-Test", "one,nosuch", "-Pages");

        Assert.Equal(2, refused.ExitCode);
        Assert.Contains("No test project tests\\nosuch.Tests (-Test)", refused.Output);
        Assert.Empty(Ran(repository));
        Assert.Equal("1", Commits(repository));

        var passed = Commit(repository, "-Test", "one");

        Assert.Equal(0, passed.ExitCode);
        Assert.Equal("2", Commits(repository));
    }

    [Fact]
    public void A_failing_test_commits_nothing_stages_nothing_and_says_the_failing_line()
    {
        using var repository = Repository();

        var result = Commit(repository, "-Test", "one,broken", "-Pages");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Tests of broken: failed with exit code 1. Nothing committed.", result.Output);
        Assert.Contains("Failed!  - Failed: 1, Passed: 2", result.Output);
        Assert.Equal(["pages False", "pages True", "test axKit False", "test one False", "test broken False"], Ran(repository));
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
