using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// Mutation testing of the scripts that gate main (<c>tools/mutants.ps1</c>, <c>docs/axKit/mutants.json</c>), run by
/// Windows PowerShell in a repository of the test's own with the real script, the real table of operators and the
/// real <c>tools/test-proofs.ps1</c>, a stand-in script and a stand-in test (a runner script): each operator makes its
/// mutant, a line held twice is passed over, a comment and the header are never mutated, the same seed makes the same
/// mutants, a mutant a test fails on is killed and one every test passes on survives, an equivalent one is left out of
/// the score, and the last line is the score with its Wilson interval. It never runs against the real gate scripts
/// (the coordinator runs -All): the maintainer, 2026-12-28, "make sure the tests are not over-fitted".
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "tests-real")]
public sealed class MutantsScriptTests
{
    private const string TableFile = "docs/axKit/mutants.json";

    /// <summary>A stand-in script with a line for each operator, a comment and a header that hold the same words.</summary>
    private const string Operators = """
        param([int]$Number)
        <#
        .SYNOPSIS
        The header says header -eq $true and exit 0, never mutated.
        #>
        # a comment says if ($Number -eq 9) { exit 1 }
        $ready = $true
        if (-not $ready) { Write-Host 'not ready' }
        if ($Number -eq 1) { Write-Host 'one' }
        if ($Number -gt 1 -or $Number -lt 0) { Write-Host 'out' }
        foreach ($each in 1..3) {
            if ($each -ne 2) {
                continue
            }
            Write-Host $each
        }
        if ($Number -lt 0) { exit 0 }
        if ($Number -eq 7) { Write-Host 'seven' }
        if ($Number -eq 7) { Write-Host 'seven' }
        exit 3
        """;

    /// <summary>A stand-in script whose first condition its test holds and whose second it does not.</summary>
    private const string Standin = """
        param([int]$Number)
        if ($Number -gt 5) { Write-Host 'big' } else { Write-Host 'small' }
        $unused = $Number -eq 3
        """;

    /// <summary>The stand-in test: a runner script that fails when the stand-in script says anything but big for 7.</summary>
    private const string Runner = """
        $here = Split-Path -Parent $MyInvocation.MyCommand.Path
        $said = (& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $here 'standin.ps1') 7) -join ' '
        if ($said -ne 'big') { exit 1 }
        exit 0
        """;

    private const string EquivalentList =
        "\"equivalent\": [{ \"script\": \"tools/standin.ps1\", \"find\": \"$unused = $Number -eq 3\", \"put\": \"$unused = $Number -ne 3\", \"why\": \"the variable is never read\" }]";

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

    /// <summary>A repository on main with one commit: the real scripts that mutants.ps1 reads, the table, and the stand-in script and runner.</summary>
    private static TempFolder Repository(string script, string? equivalent = null)
    {
        var repository = new TempFolder("mutants");
        Assert.Equal(0, Git(repository.Path, "init", "-q", "-b", "main").ExitCode);
        Git(repository.Path, "config", "user.name", "test");
        Git(repository.Path, "config", "user.email", "test");
        Git(repository.Path, "config", "core.autocrlf", "false");
        var root = SourceTexts.RepositoryRoot();
        foreach (var real in new[] { "mutants.ps1", "test-proofs.ps1", "planted-faults.ps1", "ordinal.ps1", "hand-back-record.ps1", "run-folder.ps1", "test-slot.ps1" })
        {
            repository.File("tools/" + real, File.ReadAllText(Path.Combine(root, "tools", real)));
        }

        var table = File.ReadAllText(Path.Combine(root, "docs", "axKit", "mutants.json"));
        if (equivalent is not null)
        {
            Assert.Contains("\"equivalent\": []", table);
            table = table.Replace("\"equivalent\": []", equivalent, StringComparison.Ordinal);
        }

        repository.File(TableFile, table);
        repository.File("tools/standin.ps1", script);
        repository.File("tools/standin-test.ps1", Runner);
        Assert.Equal(0, Git(repository.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The first commit").ExitCode);
        return repository;
    }

    private static ProcessResult Mutants(TempFolder repository, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = repository.Path };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "mutants.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "mutants.ps1 did not end");
        return result;
    }

    private static string LastLine(ProcessResult result) => result.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n')[^1];

    [Theory]
    [InlineData("compare-flip", "if ($Number -eq 1) { Write-Host 'one' }", "if ($Number -ne 1) { Write-Host 'one' }")]
    [InlineData("compare-flip", "if ($Number -lt 0) { exit 0 }", "if ($Number -ge 0) { exit 0 }")]
    [InlineData("logic-swap", "if ($Number -gt 1 -or $Number -lt 0) { Write-Host 'out' }", "if ($Number -gt 1 -and $Number -lt 0) { Write-Host 'out' }")]
    [InlineData("not-drop", "if (-not $ready) { Write-Host 'not ready' }", "if ($ready) { Write-Host 'not ready' }")]
    [InlineData("bool-flip", "$ready = $true", "$ready = $false")]
    [InlineData("exit-change", "if ($Number -lt 0) { exit 0 }", "if ($Number -lt 0) { exit 1 }")]
    [InlineData("exit-change", "exit 3", "exit 0")]
    [InlineData("skip-drop", "continue", "")]
    public void List_makes_each_operators_mutant_as_a_find_and_a_put_on_one_line(string operatorId, string find, string put)
    {
        using var repository = Repository(Operators);

        var result = Mutants(repository, "tools/standin.ps1", "-List", "-Count", "50", "-Operators", operatorId);

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains($"{operatorId}, line ", result.Printed);
        Assert.Contains($"find '{find}' put '{put}'", result.Printed);
    }

    [Fact]
    public void List_passes_over_a_line_held_twice_and_never_mutates_a_comment_or_the_header()
    {
        using var repository = Repository(Operators);

        var result = Mutants(repository, "tools/standin.ps1", "-List", "-Count", "100");

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains("find 'if ($Number -eq 1)", result.Printed);
        Assert.DoesNotContain("'seven'", result.Printed);
        Assert.DoesNotContain("Number -eq 9", result.Printed);
        Assert.DoesNotContain("header", result.Printed);
        Assert.DoesNotContain("SYNOPSIS", result.Printed);
    }

    [Fact]
    public void List_makes_the_same_mutants_for_the_same_seed_and_other_ones_for_another()
    {
        using var repository = Repository(Operators);

        var first = Mutants(repository, "tools/standin.ps1", "-List", "-Count", "3", "-Seed", "5");
        var again = Mutants(repository, "tools/standin.ps1", "-List", "-Count", "3", "-Seed", "5");
        var other = Mutants(repository, "tools/standin.ps1", "-List", "-Count", "3", "-Seed", "6");

        Assert.Equal(0, first.ExitCode);
        Assert.Equal(first.Printed, again.Printed);
        // The first line names the seed; the mutants are the lines after it.
        Assert.NotEqual(string.Join('\n', first.Printed.ReplaceLineEndings("\n").Split('\n').Skip(1)), string.Join('\n', other.Printed.ReplaceLineEndings("\n").Split('\n').Skip(1)));
    }

    [Fact]
    public void Run_kills_a_mutant_a_test_fails_on_and_names_the_survivor_with_its_find_and_put_and_the_score()
    {
        using var repository = Repository(Standin);

        var result = Mutants(repository, "tools/standin.ps1", "-Runner", "tools/standin-test.ps1");

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains("compare-flip, line 2: killed", result.Printed);
        Assert.Contains("compare-flip, line 3: survived", result.Printed);
        Assert.Contains("compare-flip, line 3: find '$unused = $Number -eq 3' put '$unused = $Number -ne 3'", result.Printed);
        Assert.Equal("Mutation score of tools/standin.ps1: 1 of 2, 50% (9% to 91%)", LastLine(result));
    }

    [Fact]
    public void Run_leaves_an_equivalent_survivor_out_of_the_score_and_says_why()
    {
        using var repository = Repository(Standin, EquivalentList);

        var result = Mutants(repository, "tools/standin.ps1", "-Runner", "tools/standin-test.ps1");

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains("compare-flip, line 3: equivalent, left out of the score: the variable is never read", result.Printed);
        Assert.DoesNotContain("survivor", result.Printed);
        Assert.Equal("Mutation score of tools/standin.ps1: 1 of 1, 100% (21% to 100%)", LastLine(result));
    }

    [Fact]
    public void Run_tries_nothing_when_the_tests_fail_without_a_fault()
    {
        using var repository = Repository(Standin.Replace("-gt 5", "-gt 9", StringComparison.Ordinal));

        var result = Mutants(repository, "tools/standin.ps1", "-Runner", "tools/standin-test.ps1");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("the classes fail without a fault", result.Printed);
        Assert.DoesNotContain("Mutation score of", result.Printed);
    }
}
