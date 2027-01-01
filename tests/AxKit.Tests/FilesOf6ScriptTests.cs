using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/files-of-6.ps1</c>, run by Windows PowerShell in a small repository of the test's own with a list of its
/// own: each thing its check refuses is planted once and named, an open line and an untracked file pass, the most
/// exact path claims a file, and <c>-For</c> prints what an app or a piece reads as a source. The readings of the
/// kept files (<c>docs/axKit/files-read.json</c>) are held the same way: what is unread, what a reading refuses, and
/// the closing of step 3. The repository's own list and record are run through the check in the last test.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class FilesOf6ScriptTests
{
    private const string Kept = """{ "part": "development", "fate": "kept", "paths": ["tools/", "docs/"], "why": "it is needed" }""";
    private const string Going = """{ "part": "axKit", "fate": "going", "step": 3, "next": "axEdit", "source": ["axEdit"], "paths": ["src/Old/"] }""";
    private const string Piece = """{ "part": "axKit", "fate": "kept", "paths": ["src/Old/Keep.cs"], "why": "it is general" }""";
    private const string Holds = "files-of-6: every tracked file is claimed; ";

    /// <summary>The lines of the tests of the readings: the list and the record are new, and three files are kept.</summary>
    private static readonly string[] ToRead =
    [
        """{ "part": "development", "fate": "new", "paths": ["docs/axKit/"] }""",
        """{ "part": "development", "fate": "kept", "paths": ["tools/"], "why": "it is needed", "then": "step 6: it reads the rows" }""",
        Going,
        Piece,
    ];

    private const string AllKept = "'src/Old/Keep.cs','tools/files-of-6.ps1','tools/ordinal.ps1'";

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
        Record(repository);
        Assert.Equal(0, Start("git", "-C", repository.Path, "init", "--quiet").ExitCode);
        Assert.Equal(0, Start("git", "-C", repository.Path, "add", "--all").ExitCode);
        return repository;
    }

    private static ProcessResult Run(TempFolder repository, params string[] arguments) => Start(
        SystemPrograms.PowerShell,
        ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "files-of-6.ps1"), .. arguments]);

    /// <summary>The script with options that hold a list, which -File would hand over as one text.</summary>
    private static ProcessResult RunLine(TempFolder repository, string options) => Start(
        SystemPrograms.PowerShell,
        "-NoProfile",
        "-ExecutionPolicy",
        "Bypass",
        "-Command",
        $"& '{Path.Combine(repository.Path, "tools", "files-of-6.ps1")}' {options}; exit $LASTEXITCODE");

    private static string RecordFile(TempFolder repository) => Path.Combine(repository.Path, "docs", "axKit", "files-read.json");

    private static string ListFile(TempFolder repository) => Path.Combine(repository.Path, "docs", "axKit", "files-of-6.json");

    private static void Record(TempFolder repository, params string[] entries) =>
        repository.File("docs/axKit/files-read.json", $$"""{ "about": "The readings.", "files": [ {{string.Join(",\n", entries)}} ] }""");

    private static string Entry(string path, string rest = "\"outcome\": \"holds\", \"unit\": \"u1\", \"note\": \"nothing old\"") =>
        $$"""{ "path": "{{path}}", "blob": "{{new string('a', 40)}}", {{rest}} }""";

    private static void Commit(TempFolder repository)
    {
        Assert.Equal(0, Start("git", "-C", repository.Path, "add", "--all").ExitCode);
        Assert.Equal(0, Start("git", "-C", repository.Path, "-c", "user.name=test", "-c", "user.email=test", "commit", "--quiet", "-m", "A change").ExitCode);
    }

    /// <summary>A run that is to end with this exit code; what it printed.</summary>
    private static string Printed(int exitCode, ProcessResult result)
    {
        Assert.True(result.ExitCode == exitCode, $"exit code {result.ExitCode}, not {exitCode}: {result.Printed}");
        return result.Printed;
    }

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
        Assert.Contains("development, files: new 0; kept 4; going 0; open 0.", result.Printed, StringComparison.Ordinal);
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

        using var repository = Repository(false, Kept, gone, Piece, """{ "part": "axKit", "fate": "new", "paths": ["src/Old/"] }""");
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

    [Fact]
    public void Unread_names_each_kept_file_with_its_lines_until_its_present_content_was_read()
    {
        using var repository = Repository(false, ToRead);
        Assert.Equal(0, Start("git", "-C", repository.Path, "config", "core.autocrlf", "true").ExitCode);

        var all = Printed(0, Run(repository, "-Unread"));
        Assert.Contains("in their present content: 3 of 3.", all, StringComparison.Ordinal);
        Assert.Contains("1 file, 1 line, kept by the line of src/Old/Keep.cs, part axKit. Why: it is general.", all, StringComparison.Ordinal);
        Assert.Contains("  src/Old/Keep.cs, 1 line", all, StringComparison.Ordinal);
        Assert.DoesNotContain("Window.cs", all, StringComparison.Ordinal);
        foreach (var chosen in new[] { "tools\\", "development" })
        {
            var some = Printed(0, Run(repository, "-Unread", chosen));
            Assert.Contains(": 2 files, ", some, StringComparison.Ordinal);
            Assert.DoesNotContain("  src/Old/Keep.cs", some, StringComparison.Ordinal);
        }

        Assert.Contains("No kept file's path starts with src/Nowhere", Printed(1, Run(repository, "-Unread", "src/Nowhere")), StringComparison.Ordinal);

        // The hash is the one git stores, whatever the line ends on the disk.
        repository.File("src/Old/Keep.cs", "general\r\nmended\r\n");
        Assert.Contains("3 of 3.", Printed(0, RunLine(repository, "-Check")), StringComparison.Ordinal);
        Assert.Contains("2 of 3.", Printed(0, RunLine(repository, "-Read 'src\\Old\\Keep.cs' -Outcome mended -Unit u1 -Note 'One old line went.'")), StringComparison.Ordinal);
        Assert.Equal(0, Start("git", "-C", repository.Path, "add", "--all").ExitCode);
        Assert.Contains("2 of 3.", Printed(0, Run(repository, "-Check")), StringComparison.Ordinal);

        repository.File("src/Old/Keep.cs", "changed\n");
        var changed = Printed(0, Run(repository, "-Unread"));
        Assert.Contains("3 of 3. 1 of them changed since being read.", changed, StringComparison.Ordinal);
        Assert.Contains("  src/Old/Keep.cs, 1 line, changed since it was read", changed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_reading_is_written_one_entry_a_line_sorted_by_path_and_a_second_one_takes_the_place_of_the_first()
    {
        using var repository = Repository(false, ToRead);
        Assert.Contains("Recorded: 2 files, holds.", Printed(0, RunLine(repository, "-Read 'tools/ordinal.ps1','src/Old/Keep.cs' -Outcome holds -Unit u1 -Note 'Names <no> app & \\u0027 ''none''.'")), StringComparison.Ordinal);
        Printed(0, RunLine(repository, "-Read 'src/Old/Keep.cs' -Outcome until -Unit u2 -Note 'One line stays.' -Old 'general' -Until 6 -Why 'the rows come then'"));

        var lines = File.ReadAllLines(RecordFile(repository)).Where(line => line.Contains("\"path\"", StringComparison.Ordinal)).ToArray();
        Assert.Equal(2, lines.Length);
        Assert.StartsWith("    {\"path\":\"src/Old/Keep.cs\",\"blob\":\"", lines[0], StringComparison.Ordinal);
        Assert.EndsWith("\"outcome\":\"until\",\"unit\":\"u2\",\"note\":\"One line stays.\",\"old\":[{\"words\":\"general\",\"step\":6,\"why\":\"the rows come then\"}]},", lines[0], StringComparison.Ordinal);
        Assert.StartsWith("    {\"path\":\"tools/ordinal.ps1\",", lines[1], StringComparison.Ordinal);
        Assert.EndsWith("\"note\":\"Names <no> app & \\\\u0027 'none'.\"}", lines[1], StringComparison.Ordinal);
        Assert.Contains("1 of 3.", Printed(0, Run(repository, "-Check")), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("-Read 'src/Old/Window.cs' -Outcome holds -Unit u1 -Note n", "src/Old/Window.cs is no kept file")]
    [InlineData("-Read 'src/Old/Nowhere.cs' -Outcome holds -Unit u1 -Note n", "src/Old/Nowhere.cs is no kept file")]
    [InlineData("-Read 'tools' -Outcome holds -Unit u1 -Note n", "tools is a folder or a pattern")]
    [InlineData("-Read 'tools/*.ps1' -Outcome holds -Unit u1 -Note n", "tools/*.ps1 is a folder or a pattern")]
    [InlineData("-Read 'tools/ordinal.ps1','tools/' -Outcome holds -Unit u1 -Note n", "tools/ is a folder or a pattern")]
    [InlineData("-Read 'tools/ordinal.ps1' -Outcome holds -Unit u1 -Note ' '", "-Note says what was found, and is empty")]
    [InlineData("-Read 'tools/ordinal.ps1' -Outcome holds -Note n", "-Unit says who read it, and is empty")]
    [InlineData("-Read 'tools/ordinal.ps1' -Outcome going -Unit u1 -Note n", "-Outcome is holds, mended, until, not going")]
    [InlineData("-Read 'tools/ordinal.ps1' -Outcome until -Unit u1 -Note n", "until needs -Old, -Until and -Why")]
    [InlineData("-Read 'src/Old/Keep.cs' -Outcome until -Unit u1 -Note n -Old 'elsewhere' -Until 6 -Why w", "src/Old/Keep.cs does not hold the words 'elsewhere'")]
    [InlineData("-Read 'src/Old/Keep.cs' -Outcome until -Unit u1 -Note n -Old 'general' -Until 3 -Why w", "Step 3 is no step after step 3")]
    [InlineData("-Read 'src/Old/Keep.cs' -Outcome holds -Unit u1 -Note n -Old 'general' -Until 6 -Why w", "go with the outcome until alone")]
    [InlineData("-Read 'src/Old/Keep.cs' -Outcome holds -Unit u1 -Note 'Nothing old.'", "src/Old/Keep.cs is written by a script")]
    [InlineData("-Outcome holds -Unit u1 -Note n", "name the files with -Read")]
    [InlineData("'tools/ordinal.ps1'", "goes with -Unread")]
    public void A_reading_that_says_too_little_or_names_more_than_files_records_nothing(string options, string reason)
    {
        using var repository = Repository(false, ToRead);
        if (options.Contains("Nothing old.", StringComparison.Ordinal))
        {
            repository.File("tools/pages.ps1", "param([switch]$Written)\n'src/*/Keep.cs'\nexit 0\n");
        }

        var before = File.ReadAllText(RecordFile(repository));
        Assert.Contains(reason, Printed(1, RunLine(repository, options)), StringComparison.Ordinal);
        Assert.Equal(before, File.ReadAllText(RecordFile(repository)));
    }

    [Fact]
    public void A_broken_entry_one_of_a_file_not_kept_and_a_path_twice_are_refused()
    {
        using var repository = Repository(false, ToRead);
        const string Old = "\"outcome\": \"until\", \"unit\": \"u1\", \"note\": \"n\", \"old\": ";
        Record(
            repository,
            Entry("src/Old/Window.cs"),
            Entry("src/Old/Nowhere.cs"),
            Entry("src/Old/Keep.cs", "\"outcome\": \"fine\", \"unit\": \"\""),
            Entry("tools/ordinal.ps1").Replace(new string('a', 40), "a1", StringComparison.Ordinal),
            Entry("tools/ordinal.ps1", Old + "[]"),
            Entry("tools/files-of-6.ps1", Old + """[ { "words": "x", "step": 9 } ]"""));

        var printed = Printed(1, Run(repository, "-Check"));
        foreach (var said in new[]
        {
            "The reading of src/Old/Window.cs in docs/axKit/files-read.json is of a file that is not kept or not there",
            "The reading of src/Old/Nowhere.cs in docs/axKit/files-read.json is of a file that is not kept or not there",
            "has no outcome of the list: fine",
            "says no 'unit'",
            "says no 'note'",
            "The reading of tools/ordinal.ps1 in docs/axKit/files-read.json has no hash",
            "The reading of tools/ordinal.ps1 in docs/axKit/files-read.json stands twice",
            "is until with 0 old lines",
            "has an old line that says no 'why'",
            "leaves an old line until step 9, which is no step",
        })
        {
            Assert.Contains(said, printed, StringComparison.Ordinal);
        }

        File.WriteAllText(RecordFile(repository), "{ not JSON");
        Assert.Contains("docs/axKit/files-read.json is not JSON", Printed(1, Run(repository, "-Check")), StringComparison.Ordinal);
    }

    [Fact]
    public void Step_3_is_closed_by_Close_alone_once_every_kept_file_is_read_and_a_later_edit_passes()
    {
        using var repository = Repository(false, ToRead);
        Commit(repository);
        var refused = Printed(1, Run(repository, "-Close"));
        Assert.Contains("3 of 3.", refused, StringComparison.Ordinal);
        Assert.Contains("Still there and going in step 3: 1 file.", refused, StringComparison.Ordinal);
        Assert.Contains("\"done\": false }, { \"step\": 6", File.ReadAllText(ListFile(repository)), StringComparison.Ordinal);

        // The old file goes, and its line says so.
        File.Delete(Path.Combine(repository.Path, "src", "Old", "Window.cs"));
        File.WriteAllText(ListFile(repository), File.ReadAllText(ListFile(repository)).Replace("\"step\": 3, \"next\"", "\"step\": 3, \"gone\": true, \"next\"", StringComparison.Ordinal));
        Printed(0, RunLine(repository, $"-Read {AllKept} -Outcome until -Unit u1 -Note n -Old 'e' -Until 6 -Why w"));
        Commit(repository);
        var open = File.ReadAllText(ListFile(repository));

        // Marked by hand: refused, though every file is read.
        File.WriteAllText(ListFile(repository), open.Replace("\"done\": false }, { \"step\": 6", "\"done\": true }, { \"step\": 6", StringComparison.Ordinal));
        Assert.Contains("Step 3 is marked done by hand", Printed(1, Run(repository, "-Check")), StringComparison.Ordinal);
        File.WriteAllText(ListFile(repository), open);

        Assert.Contains("Step 3 is marked done: 3 kept files", Printed(0, Run(repository, "-Close")), StringComparison.Ordinal);
        Assert.Contains("Kept files: 3, each read", Printed(0, Run(repository, "-Check")), StringComparison.Ordinal);

        // The change that closes it holds each file as it was read; a later one may change it.
        repository.File("src/Old/Keep.cs", "general, and edited");
        Assert.Contains("src/Old/Keep.cs is kept and changed since it was read", Printed(1, Run(repository, "-Check")), StringComparison.Ordinal);
        repository.File("src/Old/Keep.cs", "general");
        Commit(repository);
        repository.File("src/Old/Keep.cs", "general, and edited");
        Printed(0, Run(repository, "-Check"));

        // A kept file that was never read is refused for good, and so is a line that stays until a step that is done.
        repository.File("tools/more.ps1", "more");
        Assert.Equal(0, Start("git", "-C", repository.Path, "add", "--all").ExitCode);
        Assert.Contains("tools/more.ps1 is kept and never read", Printed(1, Run(repository, "-Check")), StringComparison.Ordinal);
        File.WriteAllText(ListFile(repository), File.ReadAllText(ListFile(repository)).Replace("\"done\": false", "\"done\": true", StringComparison.Ordinal));
        Assert.Contains("leaves 'e' until step 6, which is done", Printed(1, Run(repository, "-Check")), StringComparison.Ordinal);
    }

    [Fact]
    public void The_repositorys_own_list_and_record_hold()
    {
        var script = Path.Combine(SourceTexts.RepositoryRoot(), "tools", "files-of-6.ps1");
        Assert.Contains(Holds, Printed(0, Start(SystemPrograms.PowerShell, "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script, "-Check")), StringComparison.Ordinal);
    }
}
