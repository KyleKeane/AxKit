using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/files-of-6.ps1</c>, run by Windows PowerShell in a small repository of the test's own with a list of its
/// own: each thing its check refuses is planted once and named, an open line and an untracked file pass, the most
/// exact path claims a file, and <c>-For</c> prints what an app or a piece reads as a source. The repository's own
/// list is held by the quick checks (<c>tools/pages.ps1 -Check</c>), not here.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class FilesOf6ScriptTests
{
    private const string Kept = """{ "part": "development", "fate": "kept", "paths": ["tools/", "docs/"], "why": "it is needed" }""";
    private const string Going = """{ "part": "axKit", "fate": "going", "step": 3, "next": "axEdit", "source": ["axEdit"], "paths": ["src/Old/"] }""";
    private const string Piece = """{ "part": "axKit", "fate": "kept", "paths": ["src/Old/Keep.cs"], "why": "it is general" }""";
    private const string Holds = "files-of-6: every tracked file is claimed; ";

    private static ProcessResult Start(string program, params string[] arguments)
    {
        var start = new ProcessStartInfo(program);
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"{program} {string.Join(' ', arguments)} did not end");
        return result;
    }

    /// <summary>A repository whose git tracks the script, its helper, two old files and the list with the lines given.</summary>
    private static TempFolder Repository(bool stepDone, params string[] lines)
    {
        var repository = new TempFolder("files-of-6-script");
        foreach (var tool in new[] { "files-of-6.ps1", "ordinal.ps1" })
        {
            repository.File("tools/" + tool, File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", tool)));
        }

        repository.File("src/Old/Window.cs", "old");
        repository.File("src/Old/Keep.cs", "general");
        repository.File("docs/axKit/files-of-6.json", $$"""
            {
              "prototype": "abc1234",
              "steps": [ { "step": 3, "words": "Clear", "done": {{(stepDone ? "true" : "false")}} }, { "step": 6, "words": "Apps", "done": false } ],
              "lines": [ {{string.Join(",\n", lines)}} ]
            }
            """);
        Assert.Equal(0, Start("git", "-C", repository.Path, "init", "--quiet").ExitCode);
        Assert.Equal(0, Start("git", "-C", repository.Path, "add", "--all").ExitCode);
        return repository;
    }

    private static ProcessResult Run(TempFolder repository, params string[] arguments) => Start(
        SystemPrograms.PowerShell,
        ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "files-of-6.ps1"), .. arguments]);

    /// <summary>The check of a repository with these lines, which is to refuse, and what it printed.</summary>
    private static string Refused(bool stepDone, params string[] lines)
    {
        using var repository = Repository(stepDone, lines);
        var result = Run(repository, "-Check");
        Assert.Equal(1, result.ExitCode);
        Assert.DoesNotContain(Holds, result.Printed, StringComparison.Ordinal);
        return result.Printed;
    }

    [Fact]
    public void Every_file_claimed_passes_the_more_exact_path_wins_and_the_counts_are_given_for_each_part()
    {
        using var repository = Repository(false, Kept, Going, Piece);

        var result = Run(repository, "-Check");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("axKit, files: new 0; kept 1; going 1 (step 3: 1); open 0.", result.Printed, StringComparison.Ordinal);
        Assert.Contains("development, files: new 0; kept 3; going 0; open 0.", result.Printed, StringComparison.Ordinal);
        Assert.Contains(Holds + "0 open line(s).", result.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_tracked_file_no_line_claims_is_refused_and_one_git_does_not_track_yet_is_only_named()
    {
        Assert.Contains("src/Old/Window.cs is claimed by no line", Refused(false, Kept, Piece), StringComparison.Ordinal);

        using var repository = Repository(false, Kept, Going, Piece);
        repository.File("src/New.cs", "new");
        var result = Run(repository, "-Check");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Not tracked yet and claimed by no line of docs/axKit/files-of-6.json: src/New.cs", result.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void Two_lines_of_different_fates_that_claim_a_file_equally_are_refused_and_a_path_that_stands_twice()
    {
        var patterns = Refused(
            false,
            Kept,
            Going,
            """{ "part": "axKit", "fate": "kept", "paths": ["src/Old/K*.cs"], "why": "it is general" }""",
            """{ "part": "axKit", "fate": "going", "step": 6, "next": "axEdit", "paths": ["src/Old/*p.cs"] }""");
        Assert.Contains("src/Old/Keep.cs is claimed by src/Old/K*.cs and by src/Old/*p.cs, of different fates", patterns, StringComparison.Ordinal);

        Assert.Contains("src/Old/Keep.cs stands twice", Refused(false, Kept, Going, Piece, Piece), StringComparison.Ordinal);
    }

    [Fact]
    public void A_path_that_claims_nothing_is_refused_unless_its_line_is_new_or_gone()
    {
        const string Nowhere = """ "paths": ["src/Nowhere/"] }""";
        Assert.Contains(
            "src/Nowhere/ claims no file",
            Refused(false, Kept, Going, Piece, """{ "part": "axKit", "fate": "kept", "why": "it is general",""" + Nowhere),
            StringComparison.Ordinal);

        using var repository = Repository(
            false,
            Kept,
            Going,
            Piece,
            """{ "part": "axKit", "fate": "new", "paths": ["src/Coming/"] }""",
            """{ "part": "axKit", "fate": "going", "step": 6, "gone": true, "next": "axEdit",""" + Nowhere);
        Assert.Equal(0, Run(repository, "-Check").ExitCode);
    }

    [Fact]
    public void A_going_line_of_a_later_step_than_the_first_is_refused_until_it_says_what_runs_on_it()
    {
        var later = Going.Replace("\"step\": 3,", "\"step\": 6,", StringComparison.Ordinal);
        Assert.Contains("the line of src/Old/ goes only in step 6 and says no 'why'", Refused(false, Kept, later, Piece), StringComparison.Ordinal);

        using var repository = Repository(false, Kept, later.Replace("\"next\":", "\"why\": \"the runner is built from it\", \"next\":", StringComparison.Ordinal), Piece);
        Assert.Equal(0, Run(repository, "-Check").ExitCode);
        Assert.Contains("Stays until then: the runner is built from it.", Run(repository, "-For", "axEdit").Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_file_still_there_is_refused_once_its_step_is_done_or_its_line_says_gone_and_a_new_line_may_take_its_place()
    {
        const string Left = "src/Old/Window.cs is still there";
        var gone = Going.Replace("\"step\": 3,", "\"step\": 6, \"gone\": true,", StringComparison.Ordinal);
        Assert.Contains(Left, Refused(true, Kept, Going, Piece), StringComparison.Ordinal);
        Assert.Contains(Left, Refused(false, Kept, gone, Piece), StringComparison.Ordinal);

        using var repository = Repository(true, Kept, Going, Piece, """{ "part": "axKit", "fate": "new", "paths": ["src/Old/"] }""");
        Assert.Equal(0, Run(repository, "-Check").ExitCode);
    }

    [Fact]
    public void A_line_without_what_its_fate_needs_is_refused_and_an_open_line_with_its_question_passes_and_is_counted()
    {
        var printed = Refused(
            false,
            """{ "part": "development", "fate": "kept", "paths": ["tools/", "docs/"] }""",
            """{ "part": "axKit", "fate": "going", "step": 5, "paths": ["src/Old/"] }""",
            """{ "part": "elsewhere", "fate": "open", "paths": ["src/Old/Keep.cs"] }""");
        Assert.Contains("the line of tools/ is kept and says no 'why'", printed, StringComparison.Ordinal);
        Assert.Contains("the line of src/Old/ is going and says no 'next'", printed, StringComparison.Ordinal);
        Assert.Contains("the line of src/Old/ names step 5, which is no step of the list", printed, StringComparison.Ordinal);
        Assert.Contains("the line of src/Old/Keep.cs is open and says no 'question'", printed, StringComparison.Ordinal);
        Assert.Contains("the line of src/Old/Keep.cs is of no part: elsewhere", printed, StringComparison.Ordinal);

        using var repository = Repository(false, Kept, Going, """{ "part": "axKit", "fate": "open", "paths": ["src/Old/Keep.cs"], "question": "Who keeps it?" }""");
        var result = Run(repository, "-Check");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains(Holds + "1 open line(s).", result.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void For_prints_the_old_files_a_reader_takes_and_the_commit_that_holds_them_and_names_the_readers_when_it_knows_none()
    {
        using var repository = Repository(false, Kept, Going, Piece);

        var known = Run(repository, "-For", "axEdit");
        Assert.Equal(0, known.ExitCode);
        Assert.Contains("git show abc1234:<path>", known.Printed, StringComparison.Ordinal);
        Assert.Contains("Going, step 3, 1 file. Next: axEdit. Read by: axEdit. Paths: src/Old/", known.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("tools/", known.Printed, StringComparison.Ordinal);

        var unknown = Run(repository, "-For", "axNowhere");
        Assert.Equal(1, unknown.ExitCode);
        Assert.Contains("The readers: axEdit.", unknown.Printed, StringComparison.Ordinal);
    }
}
