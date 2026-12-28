using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// A builder's work brought to the checkout (<c>tools/bring.ps1</c>), run by Windows PowerShell in a repository of
/// the test's own with a stand-in for the guard's table and a worktree made by <c>git worktree add</c>: what the
/// worktree changed arrives staged and not committed, a file the table keeps stays out and is named with its row,
/// a commit that holds one is brought not at all, and <c>-Look</c> changes nothing. A conflict in a page is settled by
/// a stand-in for <c>tools/pages.ps1</c> writing it again, a conflict in a list both sides added to is settled with the
/// entries of both, and any other conflict stops the bring with the file named and left as git left it.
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

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"git {string.Join(' ', arguments)} did not end");
        return result;
    }

    /// <summary>
    /// A stand-in for <c>tools/pages.ps1</c>: it writes two pages from src.txt, gen.md (its words on one line) and
    /// count.md (its number of lines), and nothing else; with -Written it names those two.
    /// </summary>
    private const string PagesStandIn = """
        param([switch]$Written)
        if ($Written) { 'count.md'; 'gen.md'; exit 0 }
        $root = Split-Path -Parent $PSScriptRoot
        $lines = @(Get-Content -LiteralPath (Join-Path $root 'src.txt'))
        [IO.File]::WriteAllText((Join-Path $root 'gen.md'), 'Words: ' + ($lines -join ' ') + "`n")
        [IO.File]::WriteAllText((Join-Path $root 'count.md'), 'Lines: ' + $lines.Count + "`n")
        exit 0
        """;

    private const string Source = "one\ntwo\nthree\nfour\nfive\n";

    /// <summary>The list of what is owed, as the repository's is shaped, with the entries given.</summary>
    private static string Owed(params string[] entries) =>
        "{\n  \"about\": \"What is owed.\",\n  \"owed\": [\n" + string.Join(",\n", entries.Select(entry => "    \"" + entry + "\"")) + "\n  ]\n}\n";

    /// <summary>The changelog, as the repository's is shaped, with the lines of its Unreleased section given.</summary>
    private static string Changelog(params string[] lines) =>
        "# Changelog\n\n## Unreleased\n\n" + string.Join("", lines.Select(line => line + "\n")) + "\n## 1.0.0\n\n- axKit: the first.\n";

    /// <summary>
    /// A repository whose first commit holds a.txt, d.txt, the script, its helpers, the table and the files given;
    /// clean.
    /// </summary>
    private static TempFolder Repository(params (string Name, string Text)[] files)
    {
        var repository = new TempFolder("bring-script");
        Make(repository.Path, files);
        return repository;
    }

    /// <summary>The repository of <see cref="Repository"/> made in the folder given.</summary>
    private static void Make(string path, params (string Name, string Text)[] files)
    {
        Directory.CreateDirectory(path);
        Assert.Equal(0, Git(path, "init", "-q").ExitCode);
        Git(path, "config", "user.name", "test");
        Git(path, "config", "user.email", "test");
        Git(path, "config", "core.autocrlf", "false");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        Write(path, "a.txt", "plain\n");
        Write(path, "d.txt", "to be deleted\n");
        Write(path, "tools/bring.ps1", File.ReadAllText(Path.Combine(tools, "bring.ps1")));
        Write(path, "tools/ordinal.ps1", File.ReadAllText(Path.Combine(tools, "ordinal.ps1")));
        Write(path, "tools/hand-back-record.ps1", File.ReadAllText(Path.Combine(tools, "hand-back-record.ps1")));
        Write(path, "tools/hooks/claude-guard.json", GuardStandIn);
        foreach (var (name, text) in files)
        {
            Write(path, name, text);
        }

        Assert.Equal(0, Git(path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(path, "commit", "-q", "-m", "The first commit").ExitCode);
    }

    /// <summary>The files written in a folder and committed there.</summary>
    private static void Commit(string folder, string message, params (string Name, string Text)[] files)
    {
        foreach (var (name, text) in files)
        {
            Write(folder, name, text);
        }

        Assert.Equal(0, Git(folder, "add", "-A").ExitCode);
        Assert.Equal(0, Git(folder, "commit", "-q", "-m", message).ExitCode);
    }

    /// <summary>Whether git holds a note of a pick in progress in the repository: CHERRY_PICK_HEAD or its sequencer.</summary>
    private static bool PickNoted(TempFolder repository) =>
        Git(repository.Path, "rev-parse", "-q", "--verify", "CHERRY_PICK_HEAD").ExitCode == 0
        || Directory.Exists(Path.Combine(repository.Path, ".git", "sequencer"));

    private static string Text(string folder, string name) =>
        File.ReadAllText(Path.Combine(folder, name.Replace('/', Path.DirectorySeparatorChar))).ReplaceLineEndings("\n");

    /// <summary>A worktree of the repository on a branch of its own, in a folder made for it; the folder is the first part.</summary>
    private static (TempFolder Folder, string Path) Worktree(TempFolder repository, string branch = "builder") => Worktree(repository.Path, branch);

    private static (TempFolder Folder, string Path) Worktree(string repository, string branch = "builder")
    {
        var folder = new TempFolder("bring-worktree");
        var path = System.IO.Path.Combine(folder.Path, branch);
        Assert.Equal(0, Git(repository, "worktree", "add", "-q", "-b", branch, path).ExitCode);
        return (folder, path);
    }

    /// <summary>The why every bring of these tests gives the hand-back's gate, but the tests of the gate itself.</summary>
    private const string PassedOver = "a test of the bring itself";

    /// <summary>The hand-back records of a made-up repository: inside its .git, where git sees no change.</summary>
    private static string Records(string repository) => Path.Combine(repository, ".git", "hand-back");

    private static ProcessResult Bring(TempFolder repository, params string[] arguments) => Bring(repository.Path, arguments);

    /// <summary>A bring past the hand-back's gate, by -NoHandBack with <see cref="PassedOver"/>.</summary>
    private static ProcessResult Bring(string repository, params string[] arguments) => Gated(repository, [.. arguments, "-NoHandBack", PassedOver]);

    /// <summary>A bring that meets the hand-back's gate, the records read from <see cref="Records"/>.</summary>
    private static ProcessResult Gated(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository, "tools", "bring.ps1") }.Concat(arguments).Concat(["-HandBackFolder", Records(repository)]))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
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

    [Fact]
    public void A_conflict_in_a_page_is_written_again_by_the_pages_script_the_later_commits_follow_and_no_note_of_a_pick_is_left()
    {
        using var repository = Repository(("src.txt", Source), ("gen.md", "Words: one two three four five\n"), ("count.md", "Lines: 5\n"), ("tools/pages.ps1", PagesStandIn));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", ("src.txt", Source.Replace("one", "ONE", StringComparison.Ordinal)), ("gen.md", "Words: ONE two three four five\n"));
        // The builder's first commit changes the page too, and leaves the second page as it was: written by hand, stale.
        Commit(worktree, "There", ("src.txt", Source + "six\n"), ("gen.md", "Words: one two three four five six\n"));
        Write(worktree, "n.txt", "new\n");

        var result = Bring(repository, worktree);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        // A generated page is taken from this checkout first, then the pages are written again from the sources.
        Assert.Contains("Settled: gen.md, a generated page: this checkout's taken", result.Output);
        Assert.Contains("Written again by tools\\pages.ps1 as well: count.md.", result.Output);
        Assert.Contains("Written again by tools\\pages.ps1 as well: gen.md.", result.Output);
        Assert.Contains("Brought from builder: 4 path(s), staged and not committed here.", result.Output);
        Assert.Equal("M  count.md\nM  gen.md\nA  n.txt\nM  src.txt\n", Status(repository.Path));
        Assert.Equal("Words: ONE two three four five six\n", Text(repository.Path, "gen.md"));
        Assert.Equal("Lines: 6\n", Text(repository.Path, "count.md"));
        Assert.False(PickNoted(repository), "a note of a pick is left behind");
    }

    [Fact]
    public void Entries_both_sides_added_are_kept_in_the_lists_own_order_and_an_entry_both_added_stays_once()
    {
        using var repository = Repository(("docs/axKit/owed.json", Owed("hearing: one", "hearing: two")), ("CHANGELOG.md", Changelog("- axKit: earlier.")));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here",
            ("docs/axKit/owed.json", Owed("hearing: one", "hearing: two", "hearing: three", "live: both")),
            ("CHANGELOG.md", Changelog("- axKit: from here.", "- axKit: earlier.")));
        Write(worktree, "docs/axKit/owed.json", Owed("hearing: one", "hearing: two", "live: both", "window: four"));
        Write(worktree, "CHANGELOG.md", Changelog("- axKit: from the builder.", "- axKit: earlier."));

        var result = Bring(repository, worktree);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains("Settled: docs/axKit/owed.json, the entries of both sides kept (2 new here, 1 new from the work brought).", result.Output);
        Assert.Contains("Settled: CHANGELOG.md, the entries of both sides kept (1 new here, 1 new from the work brought).", result.Output);
        Assert.Equal("M  CHANGELOG.md\nM  docs/axKit/owed.json\n", Status(repository.Path));
        Assert.Equal(Owed("hearing: one", "hearing: two", "hearing: three", "live: both", "window: four"), Text(repository.Path, "docs/axKit/owed.json"));
        Assert.Equal(Changelog("- axKit: from the builder.", "- axKit: from here.", "- axKit: earlier."), Text(repository.Path, "CHANGELOG.md"));
        Assert.DoesNotContain("pages.ps1", result.Output);
        Assert.False(PickNoted(repository), "a note of a pick is left behind");
    }

    /// <summary>The record of planted faults, as the repository's is shaped (an entry a line), with the holders given.</summary>
    private static string Planted(params string[] holders) =>
        "{\n  \"about\": \"The planted faults.\",\n  \"entries\": [\n"
        + string.Join(",\n", holders.Select(holder => "    { \"rule\": \"procedure\", \"holder\": \"" + holder + "\", \"proof\": \"not yet\", \"why\": \"a test\" }"))
        + "\n  ]\n}\n";

    /// <summary>
    /// A builder's new check comes with its planted fault (the inventory of the errors of 2026-12-23: every entry of
    /// the record was the coordinator's at the bring): the record is a list both sides add to, settled entry by entry.
    /// </summary>
    [Fact]
    public void Planted_faults_both_sides_added_are_kept_in_the_record()
    {
        using var repository = Repository(("docs/axKit/planted-faults.json", Planted("AxKit.Tests/OneTests")));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", ("docs/axKit/planted-faults.json", Planted("AxKit.Tests/OneTests", "AxKit.Tests/HereTests")));
        Write(worktree, "docs/axKit/planted-faults.json", Planted("AxKit.Tests/OneTests", "AxKit.Tests/BuilderTests"));

        var result = Bring(repository, worktree);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains("Settled: docs/axKit/planted-faults.json, the entries of both sides kept (1 new here, 1 new from the work brought).", result.Output);
        Assert.Equal(Planted("AxKit.Tests/OneTests", "AxKit.Tests/HereTests", "AxKit.Tests/BuilderTests"), Text(repository.Path, "docs/axKit/planted-faults.json"));
        Assert.False(PickNoted(repository), "a note of a pick is left behind");
    }

    /// <summary>The table of test proofs, as the repository's is shaped (an entry a line), with the tests given.</summary>
    private static string Proofs(params string[] tests) =>
        "{\n  \"about\": \"The test proofs.\",\n  \"entries\": [\n"
        + string.Join(",\n", tests.Select(test => "    { \"kind\": \"fixed\", \"test\": \"" + test + "\", \"fault\": [{ \"file\": \"src.txt\", \"find\": \"one\", \"put\": \"two\" }], \"why\": \"a test\" }"))
        + "\n  ]\n}\n";

    /// <summary>
    /// A builder's new tests come with their proofs (the rule tests-real): the table of test proofs is a list both sides
    /// add to, settled entry by entry.
    /// </summary>
    [Fact]
    public void Test_proofs_both_sides_added_are_kept_in_the_table()
    {
        using var repository = Repository(("docs/axKit/test-proofs.json", Proofs("AxKit.Tests/OneTests.One")));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", ("docs/axKit/test-proofs.json", Proofs("AxKit.Tests/OneTests.One", "AxKit.Tests/HereTests.Here")));
        Write(worktree, "docs/axKit/test-proofs.json", Proofs("AxKit.Tests/OneTests.One", "AxKit.Tests/BuilderTests.Built"));

        var result = Bring(repository, worktree);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains("Settled: docs/axKit/test-proofs.json, the entries of both sides kept (1 new here, 1 new from the work brought).", result.Output);
        Assert.Equal(Proofs("AxKit.Tests/OneTests.One", "AxKit.Tests/HereTests.Here", "AxKit.Tests/BuilderTests.Built"), Text(repository.Path, "docs/axKit/test-proofs.json"));
        Assert.False(PickNoted(repository), "a note of a pick is left behind");
    }

    /// <summary>The table of the developers' documents, as the repository's is shaped (an entry a line), with the paths given.</summary>
    private static string Developers(params string[] paths) =>
        "{\n  \"about\": \"The developers' documents.\",\n  \"entries\": [\n"
        + string.Join(",\n", paths.Select(path => "    { \"path\": \"" + path + "\", \"why\": \"a test\" }"))
        + "\n  ]\n}\n";

    /// <summary>
    /// Every unit that adds a page under docs/axKit names it in the table of the developers' documents (the friction
    /// review of 2026-12-26: three hand-backs stopped while that list was in a test's code): the table is a list both
    /// sides add to, settled entry by entry.
    /// </summary>
    [Fact]
    public void Developers_documents_both_sides_added_are_kept_in_the_table()
    {
        using var repository = Repository(("docs/axKit/developer-documents.json", Developers("docs/axKit/one.md")));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", ("docs/axKit/developer-documents.json", Developers("docs/axKit/one.md", "docs/axKit/here.md")));
        Write(worktree, "docs/axKit/developer-documents.json", Developers("docs/axKit/one.md", "docs/axKit/built.md"));

        var result = Bring(repository, worktree);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains("Settled: docs/axKit/developer-documents.json, the entries of both sides kept (1 new here, 1 new from the work brought).", result.Output);
        Assert.DoesNotContain("Not settled", result.Output);
        Assert.Equal(Developers("docs/axKit/one.md", "docs/axKit/here.md", "docs/axKit/built.md"), Text(repository.Path, "docs/axKit/developer-documents.json"));
        Assert.False(PickNoted(repository), "a note of a pick is left behind");
    }

    [Fact]
    public void An_entry_taken_out_here_that_the_work_brought_left_alone_stays_out_beside_the_entry_it_added()
    {
        using var repository = Repository(("docs/axKit/owed.json", Owed("hearing: one", "hearing: two")));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", ("docs/axKit/owed.json", Owed("hearing: one")));
        Write(worktree, "docs/axKit/owed.json", Owed("hearing: one", "hearing: two", "window: four"));

        var result = Bring(repository, worktree);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains("Settled: docs/axKit/owed.json, the entries of both sides kept (0 new here, 1 new from the work brought, 1 taken out).", result.Output);
        Assert.Equal(Owed("hearing: one", "window: four"), Text(repository.Path, "docs/axKit/owed.json"));
    }

    [Fact]
    public void An_entry_both_sides_changed_stops_the_bring_and_names_the_file()
    {
        using var repository = Repository(("docs/axKit/owed.json", Owed("hearing: one", "hearing: two")));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", ("docs/axKit/owed.json", Owed("hearing: one", "hearing: two, changed here")));
        Write(worktree, "docs/axKit/owed.json", Owed("hearing: one", "hearing: two, changed there", "window: four"));

        var result = Bring(repository, worktree);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Not settled: docs/axKit/owed.json: both sides changed or took out the same entry, differently.", result.Output);
        Assert.Contains("git cherry-pick --abort", result.Output);
        Assert.Equal("UU docs/axKit/owed.json\n", Status(repository.Path));
        Assert.Contains("<<<<<<< ", Text(repository.Path, "docs/axKit/owed.json"));
    }

    [Fact]
    public void A_conflict_in_a_file_the_pages_script_does_not_write_stops_with_the_page_taken_from_this_checkout()
    {
        using var repository = Repository(("src.txt", Source), ("gen.md", "Words: one two three four five\n"), ("count.md", "Lines: 5\n"), ("tools/pages.ps1", PagesStandIn));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", ("src.txt", Source.Replace("one", "ONE", StringComparison.Ordinal)), ("gen.md", "Words: ONE two three four five\n"));
        Write(worktree, "src.txt", Source.Replace("one", "Uno", StringComparison.Ordinal));
        Write(worktree, "gen.md", "Words: Uno two three four five\n");

        var result = Bring(repository, worktree);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Settled: gen.md, a generated page: this checkout's taken", result.Output);
        Assert.Contains("Not settled: src.txt: tools\\pages.ps1 does not write it.", result.Output);
        // What the run wrote from the file in conflict is put back: the page stays this checkout's, staged.
        Assert.Equal("UU src.txt\n", Status(repository.Path));
        Assert.Equal("Lines: 5\n", Text(repository.Path, "count.md"));
        Assert.Equal("Words: ONE two three four five\n", Text(repository.Path, "gen.md"));
    }

    /// <summary>
    /// A stand-in for <c>tools/pages.ps1</c> that reads its JSON pages before it writes them, as the real pages do: a
    /// page holding conflict marks makes it fail. With -Written it names its pages.
    /// </summary>
    private const string JsonPagesStandIn = """
        param([switch]$Written)
        if ($Written) { 'pages/*.json'; exit 0 }
        $root = Split-Path -Parent $PSScriptRoot
        foreach ($page in @(Get-ChildItem -LiteralPath (Join-Path $root 'pages') -Filter *.json)) {
            try { $null = [IO.File]::ReadAllText($page.FullName) | ConvertFrom-Json -ErrorAction Stop } catch { Write-Host "pages: $($page.Name) does not read"; exit 1 }
        }
        $lines = @(Get-Content -LiteralPath (Join-Path $root 'src.txt'))
        [IO.File]::WriteAllText((Join-Path $root 'pages\count.json'), '{ "lines": ' + $lines.Count + ' }' + "`n")
        exit 0
        """;

    [Fact]
    public void A_json_page_in_conflict_is_taken_from_this_checkout_before_the_pages_script_is_asked()
    {
        using var repository = Repository(("src.txt", Source), ("pages/count.json", "{ \"lines\": 5 }\n"), ("tools/pages.ps1", JsonPagesStandIn));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", ("src.txt", Source.Replace("one", "ONE", StringComparison.Ordinal)), ("pages/count.json", "{ \"lines\": 5, \"here\": 1 }\n"));
        Write(worktree, "src.txt", Source + "six\n");
        Write(worktree, "pages/count.json", "{ \"lines\": 6 }\n");

        var result = Bring(repository, worktree);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains("Settled: pages/count.json, a generated page: this checkout's taken", result.Output);
        Assert.DoesNotContain("Not settled", result.Output);
        Assert.Equal("{ \"lines\": 6 }\n", Text(repository.Path, "pages/count.json"));
        Assert.Equal("M  pages/count.json\nM  src.txt\n", Status(repository.Path));
        Assert.False(PickNoted(repository), "a note of a pick is left behind");
    }

    [Fact]
    public void A_document_both_sides_changed_on_one_long_line_is_merged_phrase_by_phrase_with_its_line_ends()
    {
        const string spec = "# Spec\r\n\r\nThe window opens; it reads the list, says its name, and waits.\r\nThe end.\r\n";
        using var repository = Repository(("docs/SPEC.md", spec));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", ("docs/SPEC.md", spec.Replace("reads the list", "reads the whole list", StringComparison.Ordinal)));
        Write(worktree, "docs/SPEC.md", spec.Replace("and waits.", "and waits for a key.", StringComparison.Ordinal));

        var result = Bring(repository, worktree);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains("Settled: docs/SPEC.md, merged phrase by phrase", result.Output);
        Assert.Equal("M  docs/SPEC.md\n", Status(repository.Path));
        Assert.Equal(
            "# Spec\r\n\r\nThe window opens; it reads the whole list, says its name, and waits for a key.\r\nThe end.\r\n",
            File.ReadAllText(Path.Combine(repository.Path, "docs", "SPEC.md")));
    }

    [Fact]
    public void A_document_both_sides_changed_in_the_same_phrase_is_left_as_git_left_it()
    {
        const string spec = "# Spec\n\nThe window opens; it reads the list, says its name, and waits.\n";
        using var repository = Repository(("docs/SPEC.md", spec));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", ("docs/SPEC.md", spec.Replace("says its name", "says its title", StringComparison.Ordinal)));
        Write(worktree, "docs/SPEC.md", spec.Replace("says its name", "says its full name", StringComparison.Ordinal));

        var result = Bring(repository, worktree);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Not merged phrase by phrase: docs/SPEC.md: both sides changed the same phrase.", result.Output);
        Assert.Contains("Not settled: docs/SPEC.md:", result.Output);
        Assert.Equal("UU docs/SPEC.md\n", Status(repository.Path));
        Assert.Contains("<<<<<<< ", Text(repository.Path, "docs/SPEC.md"));
    }

    /// <summary>
    /// A statement of the repository and the root CLAUDE.md are never merged phrase by phrase, even where the phrases
    /// would join cleanly (the phase's reading of 2026-12-22): the conflict is named and left as git left it, for a
    /// person. A CLAUDE.md in a folder is a document like any other.
    /// </summary>
    [Theory]
    [InlineData("PRIVACY.md")]
    [InlineData("SECURITY.md")]
    [InlineData("LICENSE.md")]
    [InlineData("CLAUDE.md")]
    [InlineData("docs/PRIVACY.md")]
    public void A_statement_or_the_root_claude_md_is_never_merged_phrase_by_phrase(string name)
    {
        const string statement = "# Statement\n\nThe app keeps nothing; it sends nothing, and it asks first.\n";
        using var repository = Repository((name, statement));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", (name, statement.Replace("keeps nothing", "keeps nothing of yours", StringComparison.Ordinal)));
        Write(worktree, name, statement.Replace("and it asks first.", "and it asks you first.", StringComparison.Ordinal));

        var result = Bring(repository, worktree);

        Assert.Equal(1, result.ExitCode);
        Assert.DoesNotContain("merged phrase by phrase (", result.Output);
        Assert.Contains("Not settled: " + name + ":", result.Output);
        Assert.Contains("never merged phrase by phrase: left as git left it, for a person.", result.Output);
        Assert.Equal("UU " + name + "\n", Status(repository.Path));
        Assert.Contains("<<<<<<< ", Text(repository.Path, name));
    }

    [Fact]
    public void A_claude_md_in_a_folder_is_still_merged_phrase_by_phrase()
    {
        const string notes = "# Notes\n\nThe app keeps nothing; it sends nothing, and it asks first.\n";
        using var repository = Repository(("src/App/CLAUDE.md", notes));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", ("src/App/CLAUDE.md", notes.Replace("keeps nothing", "keeps nothing of yours", StringComparison.Ordinal)));
        Write(worktree, "src/App/CLAUDE.md", notes.Replace("and it asks first.", "and it asks you first.", StringComparison.Ordinal));

        var result = Bring(repository, worktree);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains("Settled: src/App/CLAUDE.md, merged phrase by phrase", result.Output);
    }

    /// <summary>The command inventory as the repository's is shaped, one app a line, with the two apps' rows given.</summary>
    private static string Inventory(string first, string second) =>
        "{\n  \"format\": \"axkit-window-commands 1\",\n  \"apps\": [\n"
        + "    {\"app\": \"axA\", \"commands\": [" + first + "]},\n"
        + "    {\"app\": \"axB\", \"commands\": [" + second + "]}\n  ]\n}\n";

    [Fact]
    public void A_conflict_in_the_command_inventory_keeps_this_checkouts_version_and_names_the_window_runs_owed()
    {
        // The inventory is written by a run of the windows, never joined as text: this checkout's stays, and the apps
        // whose rows the work changed (axA, axB) or whose scripts it changed (axC) are owed a run that writes them.
        var here = Inventory("{\"label\": \"One here\", \"key\": \"f1\"}", "{\"label\": \"Two\", \"key\": \"f2\"}");
        using var repository = Repository(
            ("docs/axKit/window-commands.json", Inventory("{\"label\": \"One\", \"key\": \"f1\"}", "{\"label\": \"Two\", \"key\": \"f2\"}")),
            ("tests/scripts/axA/1-a.txt", "a\n"), ("tests/scripts/axB/1-b.txt", "b\n"), ("tests/scripts/axC/1-c.txt", "c\n"));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", ("docs/axKit/window-commands.json", here));
        Write(worktree, "docs/axKit/window-commands.json", Inventory("{\"label\": \"One there\", \"key\": \"f1\"}", "{\"label\": \"Two\", \"key\": \"f3\"}"));
        Write(worktree, "tests/scripts/axC/2-c.txt", "c, more\n");

        var result = Bring(repository, worktree);

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        Assert.Contains("Settled: docs/axKit/window-commands.json, this checkout's taken whole: a run of the windows writes it, never a join of its text.", result.Output);
        Assert.Contains(@"Owed: the window runs of axA, axB, axC, since this checkout's docs/axKit/window-commands.json was kept: .\tools\run-scripts.ps1 tests\scripts\axA tests\scripts\axB tests\scripts\axC -Inventory write, then .\tools\workflows.ps1, and commit what they write.", result.Output);
        Assert.Equal(here, Text(repository.Path, "docs/axKit/window-commands.json"));
        Assert.Equal("A  tests/scripts/axC/2-c.txt\n", Status(repository.Path));
        Assert.False(PickNoted(repository), "a note of a pick is left behind");
    }

    [Fact]
    public void A_bring_keeps_a_builders_time_in_the_log_of_times_beside_the_checkout()
    {
        // The checkout in a folder of its own, with the management repository's notes folder beside it, as on the
        // development computer: the helpers of the log are beside the script there, and so the line is written.
        using var outer = new TempFolder("bring-times");
        var checkout = Path.Combine(outer.Path, "checkout");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        Make(checkout, [.. new[] { "time-log.ps1", "siblings.ps1", "work-folders.ps1" }.Select(name => ("tools/" + name, File.ReadAllText(Path.Combine(tools, name))))]);
        Directory.CreateDirectory(Path.Combine(outer.Path, "axkit-management"));
        var (folder, worktree) = Worktree(checkout);
        using var _ = folder;
        Write(worktree, "n.txt", "new\n");

        var result = Bring(checkout, worktree, "-Item", "the page of what a change touches");

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        var log = Path.Combine(outer.Path, "axkit-management", ".process", "times.jsonl");
        Assert.True(File.Exists(log), "no line of times was written: " + result.Output);
        var lines = File.ReadAllLines(log);
        Assert.Single(lines);
        Assert.Matches("^\\{\"kind\":\"builder\",\"what\":\"the page of what a change touches\",\"started\":\"[^\"]+\",\"seconds\":\\d+,\"waited\":0,\"passed\":true\\}$", lines[0]);
    }

    /// <summary>A tool of the repository, as a file of the made-up one.</summary>
    private static (string Name, string Text) Tool(string name) =>
        ("tools/" + name, File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", name)));

    /// <summary>A text of the lines given, each ended with a carriage return and a line feed.</summary>
    private static string WithReturns(int lines, string line) => string.Concat(Enumerable.Repeat(line + "\r\n", lines));

    [Fact]
    public void A_bring_and_a_look_say_what_the_commit_will_meet_notes_against_the_tests_limit_and_scripts_of_one_number()
    {
        // NotesTests' own source, as it is: the limit and which files count are read from it, never typed again.
        using var repository = Repository(
            ("tests/AxKit.Tests/NotesTests.cs", File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tests", "AxKit.Tests", "NotesTests.cs"))),
            ("src/AxA/CLAUDE.md", "# axA\n"),
            ("tests/scripts/axFile/19-here.txt", "# Goal: here\n"),
            ("tests/scripts/axFile/03b-other.txt", "# Goal: other\n"));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        // 20 lines of 5 bytes and a carriage return: 100 bytes as NotesTests counts them.
        Write(worktree, "src/AxA/CLAUDE.md", WithReturns(20, "axA."));
        Write(worktree, "src/AxB/notes/big.md", new string('n', 200000));
        Write(worktree, "docs/other.md", new string('d', 200000));
        Write(worktree, "tests/scripts/axFile/19-brought.txt", "# Goal: brought\n");
        Write(worktree, "tests/scripts/axFile/03-not-03b.txt", "# Goal: its own number\n");
        Write(worktree, "tests/scripts/axFile/20-free.txt", "# Goal: free\n");

        var look = Bring(repository, worktree, "-Look");
        var result = Bring(repository, worktree);

        foreach (var run in new[] { look, result })
        {
            Assert.True(run.ExitCode == 0, run.Output + run.Error);
            var printed = run.Printed.ReplaceLineEndings("\n");
            Assert.Contains("What the commit will meet:\n", printed);
            Assert.Contains("  Notes under the limit: src/AxA/CLAUDE.md is 100 bytes, ", printed);
            Assert.Matches(@"Notes under the limit: src/AxA/CLAUDE\.md is 100 bytes, \d+ left of \d+ \(NotesTests\)\.", printed);
            Assert.Matches(@"  Notes over the limit: src/AxB/notes/big\.md is 200000 bytes, at most \d+ \(NotesTests\): split it by kind into a notes folder under a short index before the commit\.", printed);
            Assert.Contains("  Window scripts with one number in tests/scripts/axFile: 19-brought.txt (brought) and 19-here.txt (here) both have 19; renumber the one brought before the commit.", printed);
            Assert.DoesNotContain("docs/other.md", printed);
            Assert.DoesNotContain("03-not-03b", printed);
            Assert.DoesNotContain("03b-other", printed);
            Assert.DoesNotContain("20-free", printed);
            // The section comes before the step it prepares.
            Assert.True(printed.IndexOf("What the commit will meet:", StringComparison.Ordinal) < printed.IndexOf("Next: ", StringComparison.Ordinal), printed);
        }
    }

    [Fact]
    public void A_notes_limit_that_does_not_read_is_said_and_a_bring_with_nothing_to_say_has_no_section()
    {
        using var repository = Repository(("tests/AxKit.Tests/NotesTests.cs", "public sealed class NotesTests { }\n"));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "n.txt", "new\n");
        var quiet = Bring(repository, worktree, "-Look");
        Write(worktree, "src/AxA/CLAUDE.md", "# axA\n");

        var said = Bring(repository, worktree, "-Look");

        Assert.True(quiet.ExitCode == 0, quiet.Output + quiet.Error);
        Assert.DoesNotContain("What the commit will meet", quiet.Output);
        Assert.True(said.ExitCode == 0, said.Output + said.Error);
        Assert.Contains("  Notes not measured: its constant NotesAtMost does not read in tests\\AxKit.Tests\\NotesTests.cs; the limit is NotesTests' own.", said.Output);
    }

    /// <summary>
    /// A bring taken back before its commit (2026-12-23: thirteen files restored by name and the record's entry cut by
    /// hand): -Look names what would go and changes nothing; -TakeBack puts every file of the bring back as the last
    /// commit has it, removes a file new in the bring, and takes the entry out of the record; a second take-back finds
    /// no bring, and a commit made after a bring is never undone.
    /// </summary>
    [Fact]
    public void A_bring_is_taken_back_whole_with_its_entry_and_never_after_a_commit()
    {
        using var repository = Repository(Tool("tracking-lines.ps1"), Tool("bring-record.ps1"));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "a.txt", "plain, and more\n");
        Write(worktree, "n.txt", "new\n");
        Assert.Equal(0, Bring(repository, worktree, "-Item", "a bring to take back").ExitCode);
        Assert.NotEqual(string.Empty, Status(repository.Path));

        var look = Bring(repository, worktree, "-TakeBack", "-Look");
        Assert.True(look.ExitCode == 0, look.Output + look.Error);
        Assert.Contains("Would take back: a.txt (put back as the last commit has it).", look.Output);
        Assert.Contains("Would take back: n.txt (new in the bring: removed).", look.Output);
        Assert.Equal("plain, and more\n", Text(repository.Path, "a.txt"));

        var taken = Bring(repository, worktree, "-TakeBack");
        Assert.True(taken.ExitCode == 0, taken.Output + taken.Error);
        Assert.Equal(string.Empty, Status(repository.Path));
        Assert.Equal("plain\n", Text(repository.Path, "a.txt"));
        Assert.False(File.Exists(Path.Combine(repository.Path, "n.txt")));
        var record = Path.Combine(repository.Path, ".git", "axkit-brought.json");
        Assert.DoesNotContain(File.ReadAllLines(record), line => line.Contains("\"worktree\"", StringComparison.Ordinal));
        Assert.Contains("Taken out of the record of brings: the bring of builder", taken.Output);

        var again = Bring(repository, worktree, "-TakeBack");
        Assert.Equal(2, again.ExitCode);
        Assert.Contains("holds no bring of builder", again.Output);

        // Brought again and committed: the take-back refuses, since the commit may hold the work.
        Assert.Equal(0, Bring(repository, worktree).ExitCode);
        Thread.Sleep(1100);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The work committed").ExitCode);
        var late = Bring(repository, worktree, "-TakeBack");
        Assert.Equal(1, late.ExitCode);
        Assert.Contains("last commit was made after the bring", late.Output);
        Assert.Equal("plain, and more\n", Text(repository.Path, "a.txt"));
    }

    /// <summary>
    /// The builders' worktrees cleared (2026-12-22: 99 judged by hand): each judged by its lines against HEAD, never by
    /// a count of commits; one whose every added line HEAD holds goes, clean or with changes not committed that HEAD
    /// holds; one with a line HEAD lacks, committed or not, stays and is named with its label; nothing goes without
    /// -Write, and the branches left are written as lines for the maintainer, never deleted.
    /// </summary>
    [Fact]
    public void Clear_removes_the_worktrees_this_checkout_holds_line_by_line_and_writes_their_branches_for_the_maintainer()
    {
        using var repository = Repository(Tool("tracking-lines.ps1"), Tool("bring-record.ps1"));
        Git(repository.Path, "branch", "-M", "main");
        File.AppendAllText(Path.Combine(repository.Path, ".git", "info", "exclude"), ".claude/\n");
        string Made(string name)
        {
            var path = Path.Combine(repository.Path, ".claude", "worktrees", name);
            Assert.Equal(0, Git(repository.Path, "worktree", "add", "-q", "-b", "worktree-" + name, path).ExitCode);
            return path;
        }

        var held = Made("held");
        Commit(held, "Held work", ("h.txt", "held line\n"));
        var lacking = Made("lacking");
        Commit(lacking, "Work main lacks", ("l.txt", "only here\n"));
        var dirty = Made("dirty");
        Write(dirty, "a.txt", "plain\nnot committed\n");
        var dirtyHeld = Made("dirtyheld");
        Write(dirtyHeld, "u.txt", "on main too\n");
        // Main holds the held work by its content, reworded around it, and the file not committed of the other.
        Commit(repository.Path, "The held work by hand", ("h.txt", "a line of main\nheld line\n"), ("u.txt", "on main too\n"));
        using var briefs = new TempFolder("bring-briefs");
        briefs.File("brief-lacking-work.md", "The worktree lacking does the lacking work.\n");

        var look = Bring(repository, "-Clear", "-BriefFolder", briefs.Path);

        Assert.True(look.ExitCode == 0, look.Output + look.Error);
        var lookLines = (look.Output ?? string.Empty).ReplaceLineEndings("\n").Split('\n');
        Assert.Contains(lookLines, line => line.StartsWith("Would remove: held (changes h.txt)", StringComparison.Ordinal));
        Assert.Contains(lookLines, line => line.StartsWith("Would remove: dirtyheld (changes u.txt)", StringComparison.Ordinal));
        Assert.Contains("Kept: lacking (branch worktree-lacking; its brief: brief-lacking-work.md): 1 line(s) or file(s) this checkout lacks, in l.txt.", look.Output);
        Assert.Contains("Kept: dirty (branch worktree-dirty; changes a.txt): 1 line(s) or file(s) this checkout lacks, in a.txt, changes not committed among them.", look.Output);
        Assert.Contains("Nothing was removed", look.Output);
        Assert.True(Directory.Exists(held) && Directory.Exists(dirtyHeld));

        var branchFile = Path.Combine(briefs.Path, "branches.txt");
        var cleared = Bring(repository, "-Clear", "-Write", "-BranchFile", branchFile, "-BriefFolder", briefs.Path);

        Assert.True(cleared.ExitCode == 0, cleared.Output + cleared.Error);
        Assert.False(Directory.Exists(held), cleared.Output);
        Assert.False(Directory.Exists(dirtyHeld), cleared.Output);
        Assert.True(Directory.Exists(lacking) && Directory.Exists(dirty));
        Assert.Equal(["git branch -D worktree-dirtyheld", "git branch -D worktree-held"], File.ReadAllLines(branchFile).Order(StringComparer.Ordinal));
        // The branches are the maintainer's: still there.
        Assert.Equal(0, Git(repository.Path, "rev-parse", "--verify", "-q", "worktree-held").ExitCode);
        Assert.Contains("Worktrees under .claude\\worktrees: 4 judged, removed 2, kept 2.", cleared.Output);
    }

    /// <summary>
    /// A worktree the record of brings holds is judged by the record (2026-12-27: nine brought and pushed were kept for
    /// lines main changed on purpose): clean at the head brought, its bring on origin/main, it goes though main rewrote
    /// a brought line. One that committed or wrote after its bring, and one whose bring is not pushed, is judged by its
    /// lines and stays.
    /// </summary>
    [Fact]
    public void Clear_removes_a_pushed_bring_by_the_record_though_main_rewrote_its_line_and_keeps_one_changed_since()
    {
        using var repository = Repository(Tool("tracking-lines.ps1"), Tool("bring-record.ps1"));
        Git(repository.Path, "branch", "-M", "main");
        File.AppendAllText(Path.Combine(repository.Path, ".git", "info", "exclude"), ".claude/\n");
        string Brought(string name)
        {
            var path = Path.Combine(repository.Path, ".claude", "worktrees", name);
            Assert.Equal(0, Git(repository.Path, "worktree", "add", "-q", "-b", "worktree-" + name, path).ExitCode);
            Commit(path, "Work", (name + ".txt", "brought line\n"));
            var brought = Bring(repository, path, "-Item", "the work of " + name);
            Assert.True(brought.ExitCode == 0, brought.Output + brought.Error);
            Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The bring of " + name).ExitCode);
            return path;
        }

        var rewritten = Brought("rewritten");
        var wentOn = Brought("wenton");
        var written = Brought("written");
        Commit(repository.Path, "Main rewrites the brought lines", ("rewritten.txt", "another line\n"), ("wenton.txt", "another line\n"), ("written.txt", "another line\n"));
        Assert.Equal(0, Git(repository.Path, "update-ref", "refs/remotes/origin/main", "HEAD").ExitCode);
        var unpushed = Brought("unpushed");
        Commit(repository.Path, "Main rewrites the line not pushed", ("unpushed.txt", "another line\n"));
        Commit(wentOn, "Work after the bring", ("after.txt", "after\n"));
        Write(written, "later.txt", "not committed\n");

        var cleared = Bring(repository, "-Clear", "-Write", "-BranchFile", Path.Combine(repository.Path, ".git", "branches.txt"));

        Assert.True(cleared.ExitCode == 0, cleared.Output + cleared.Error);
        Assert.Contains("Removed: rewritten (brought as: the work of rewritten): brought: the record holds it at its head, its unit pushed.", cleared.Output);
        Assert.False(Directory.Exists(rewritten), cleared.Output);
        Assert.True(Directory.Exists(wentOn) && Directory.Exists(written) && Directory.Exists(unpushed), cleared.Output);
        Assert.Contains("Worktrees under .claude\\worktrees: 4 judged, removed 1, kept 3.", cleared.Output);
    }

    /// <summary>The session's line about the worktrees, from tools/bring-record.ps1 in the made-up repository: the line, then True or False for whether it asks.</summary>
    private static string[] WorktreesLine(string repository, string listFile)
    {
        var tools = Path.Combine(repository, "tools");
        var command = $". '{Path.Combine(tools, "ordinal.ps1")}'; . '{Path.Combine(tools, "tracking-lines.ps1")}'; . '{Path.Combine(tools, "bring-record.ps1")}'; "
            + $"$summary = Get-WorktreesSummary '{repository}' '{listFile}' 'LIST'; $summary.Line; $summary.Asked";
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", command })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "Get-WorktreesSummary did not end");
        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        return result.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n');
    }

    [Fact]
    public void A_bring_is_kept_in_the_record_of_brings_and_the_sessions_line_tells_brought_older_and_not_yet_brought()
    {
        using var repository = Repository(Tool("tracking-lines.ps1"), Tool("bring-record.ps1"));
        Git(repository.Path, "branch", "-M", "main");
        // A worktree made before the record began, its work never brought: git made its folder an hour ago.
        var (olderFolder, older) = Worktree(repository, "older");
        using var _older = olderFolder;
        Commit(older, "Older work", ("o.txt", "older\n"));
        Directory.SetCreationTime(Path.Combine(repository.Path, ".git", "worktrees", "older"), DateTime.Now.AddHours(-1));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "n.txt", "new\n");

        var result = Bring(repository, worktree, "-Item", "the record of brings");

        Assert.True(result.ExitCode == 0, result.Output + result.Error);
        var record = Path.Combine(repository.Path, ".git", "axkit-brought.json");
        Assert.True(File.Exists(record), "no record of the bring: " + result.Output);
        var head = Git(worktree, "rev-parse", "HEAD").Printed.Trim();
        var stood = Git(worktree, "rev-parse", "HEAD~1").Printed.Trim();
        var lines = File.ReadAllLines(record);
        var entry = Assert.Single(lines, line => line.Contains("\"worktree\"", StringComparison.Ordinal));
        Assert.Matches("^    \\{\"worktree\": \"builder\", \"stood\": \"" + stood + "\", \"head\": \"" + head
            + "\", \"time\": \"\\d{4}-\\d\\d-\\d\\dT\\d\\d:\\d\\d:\\d\\d[+-]\\d\\d:\\d\\d\", \"item\": \"the record of brings\", \"settled\": \"here\", \"noHandBack\": \"" + PassedOver + "\"\\}$", entry);

        // Every worktree with work main lacks is brought or older: the line says so in one, and asks for nothing.
        var listFile = Path.Combine(folder.Path, "list", "worktrees.txt");
        Assert.Equal(
            ["worktrees: 2 with work main lacks: 1 brought, by the record of tools\\bring.ps1 (the maintainer may remove them); 1 made before the record of brings began; every name in LIST: ok", "False"],
            WorktreesLine(repository.Path, listFile));
        Assert.Equal(
            ["brought: builder (builder, 1 commit(s) main lacks)", "made before the record of brings began: older (older, 1 commit(s) main lacks)"],
            File.ReadAllLines(listFile));

        // A worktree made since, not brought, is named and asks; so is a brought one that went on working.
        var (secondFolder, second) = Worktree(repository, "second");
        using var _second = secondFolder;
        Commit(second, "Second work", ("s.txt", "second\n"));
        Commit(worktree, "More work", ("m.txt", "more\n"));
        Assert.Equal(
            ["worktrees: 3 with work main lacks: 2 not yet brought (builder, second): bring each with tools\\bring.ps1 once its checks pass; 1 made before the record of brings began; every name in LIST", "True"],
            WorktreesLine(repository.Path, listFile));
    }

    /// <summary>
    /// A hand-back record of the worktree, written by the made-up repository's tools/hand-back-record.ps1 as
    /// tools/hand-back.ps1 writes one: its state the worktree's now, its head the worktree's or the one given, its
    /// verdict the one given, its unit u9 and its report R:\u9.md, or the one given.
    /// </summary>
    private static void HandBackRecord(string repository, string worktree, string verdict, string head = "", string report = @"R:\u9.md")
    {
        var tools = Path.Combine(repository, "tools");
        var headWords = head.Length > 0 ? $"'{head}'" : $"(Get-WorktreeHead '{worktree}')";
        var command = $". '{Path.Combine(tools, "ordinal.ps1")}'; . '{Path.Combine(tools, "hand-back-record.ps1")}'; "
            + $"$record = [ordered]@{{ unit = 'u9'; worktree = 'builder'; base = 'b'; head = {headWords}; state = (Get-WorktreeState '{worktree}'); at = 'now'; verdict = '{verdict}'; "
            + $"checks = @([ordered]@{{ id = 'pages'; ok = ('{verdict}' -eq 'ok'); file = 'p.txt' }}); report = '{report}' }}; "
            + $"Write-HandBackRecord (Get-HandBackPath '{worktree}' '{Records(repository)}') $record";
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", command })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "the hand-back record was not written");
        Assert.True(result.ExitCode == 0, result.Output + result.Error);
    }

    private const string Mend = @"The one command that mends it, from the root of the worktree builder, as one background task: .\tools\hand-back.ps1 -Unit ";

    /// <summary>
    /// The hand-back's gate (the tooling plan of 2026-12-25, section 2): a worktree whose record is missing, refused,
    /// of another head or of another state brings nothing, exit 2, the condition named with the command that mends it
    /// and nothing committed in the worktree; a record that holds lets the bring through, and its entry in the record
    /// of brings carries no why.
    /// </summary>
    [Fact]
    public void A_worktree_whose_hand_back_does_not_hold_brings_nothing_and_each_condition_is_named_with_its_mend()
    {
        using var repository = Repository(Tool("tracking-lines.ps1"), Tool("bring-record.ps1"));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "n.txt", "new\n");

        var none = Gated(repository.Path, worktree);
        HandBackRecord(repository.Path, worktree, "refused");
        var refused = Gated(repository.Path, worktree);
        HandBackRecord(repository.Path, worktree, "ok", "0123456789012345678901234567890123456789");
        var otherHead = Gated(repository.Path, worktree);
        HandBackRecord(repository.Path, worktree, "ok");
        Write(worktree, "n.txt", "new, and changed since\n");
        var stale = Gated(repository.Path, worktree);

        Assert.Equal(2, none.ExitCode);
        Assert.Contains("Nothing brought: the hand-back of builder does not hold (no record): no hand-back record (", none.Output);
        Assert.Contains(Mend + "<unit> -Report <report file>", none.Output);
        Assert.Equal(2, refused.ExitCode);
        Assert.Contains("Nothing brought: the hand-back of builder does not hold (refused): the hand-back was refused (1 to mend: pages)", refused.Output);
        Assert.Contains(Mend + @"u9 -Report R:\u9.md", refused.Output);
        Assert.Equal(2, otherHead.ExitCode);
        Assert.Contains("does not hold (other head): the worktree stands on ", otherHead.Output);
        Assert.Equal(2, stale.ExitCode);
        Assert.Contains("does not hold (stale state): the worktree changed since its hand-back", stale.Output);
        Assert.Equal("", Status(repository.Path));
        Assert.Equal("1", Commits(worktree));

        HandBackRecord(repository.Path, worktree, "ok");
        var held = Gated(repository.Path, worktree, "-Item", "the gate");

        Assert.True(held.ExitCode == 0, held.Output + held.Error);
        Assert.Contains("Hand-back: ok, its record holds this worktree's state (unit u9)", held.Output);
        Assert.Equal("A  n.txt\n", Status(repository.Path));
        var entry = Assert.Single(File.ReadAllLines(Path.Combine(repository.Path, ".git", "axkit-brought.json")), line => line.Contains("\"worktree\"", StringComparison.Ordinal));
        Assert.EndsWith("\"settled\": \"here\"}", entry);
    }

    /// <summary>
    /// The bring leaves a worktree as it found it (the friction review of 2026-12-26: a refused item left the files
    /// staged, and the next bring said "stale state"): a commit the commit-msg hook refuses there, as the repository's
    /// refuses an item whose words are not found, unstages the files again, none of them touched, and the hand-back
    /// still holds for the next bring.
    /// </summary>
    [Fact]
    public void A_commit_refused_in_the_worktree_leaves_its_files_unstaged_and_its_hand_back_holding()
    {
        using var repository = Repository();
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "a.txt", "plain, and more\n");
        Write(worktree, "n.txt", "new\n");
        var before = Status(worktree);
        HandBackRecord(repository.Path, worktree, "ok");
        // The made-up repository's own hooks, outside it, whatever the computer's git says of hooks.
        var hooks = Path.Combine(folder.Path, "hooks");
        Assert.Equal(0, Git(repository.Path, "config", "core.hooksPath", hooks.Replace('\\', '/')).ExitCode);
        var hook = Path.Combine(hooks, "commit-msg");
        Write(folder.Path, "hooks/commit-msg", "#!/bin/sh\necho 'commit-msg: no item has these words' >&2\nexit 1\n");

        var refused = Gated(repository.Path, worktree, "-Item", "words of no item");
        var after = Status(worktree);
        File.Delete(hook);
        var again = Gated(repository.Path, worktree, "-Item", "the gate");

        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("Nothing brought: git commit in builder ended with exit code 1.", refused.Output);
        Assert.Contains("Left as the bring found it: the worktree builder", refused.Output);
        Assert.Equal(" M a.txt\n?? n.txt\n", before);
        Assert.Equal(before, after);
        Assert.Equal("plain, and more\n", Text(worktree, "a.txt"));
        Assert.True(again.ExitCode == 0, again.Output + again.Error);
        Assert.Contains("Hand-back: ok, its record holds this worktree's state (unit u9)", again.Output);
        Assert.Equal("M  a.txt\nA  n.txt\n", Status(repository.Path));
    }

    /// <summary>
    /// A conflict the bring cannot settle leaves the checkout as git left it, and the worktree as the bring found it:
    /// the commit the bring made there taken back off its HEAD, its file unstaged and untouched, its hand-back holding.
    /// </summary>
    [Fact]
    public void A_conflict_not_settled_leaves_the_worktree_as_the_bring_found_it()
    {
        using var repository = Repository(("docs/axKit/owed.json", Owed("hearing: one", "hearing: two")));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Commit(repository.Path, "Here", ("docs/axKit/owed.json", Owed("hearing: one", "hearing: two, changed here")));
        Write(worktree, "docs/axKit/owed.json", Owed("hearing: one", "hearing: two, changed there", "window: four"));
        HandBackRecord(repository.Path, worktree, "ok");

        var refused = Gated(repository.Path, worktree, "-Item", "the conflict");
        var look = Gated(repository.Path, worktree, "-Look");

        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("Not settled: docs/axKit/owed.json", refused.Output);
        Assert.Contains("Left as the bring found it: the worktree builder", refused.Output);
        Assert.Equal("UU docs/axKit/owed.json\n", Status(repository.Path));
        Assert.Equal(" M docs/axKit/owed.json\n", Status(worktree));
        Assert.Equal("1", Commits(worktree));
        Assert.Equal(Owed("hearing: one", "hearing: two, changed there", "window: four"), Text(worktree, "docs/axKit/owed.json"));
        Assert.True(look.ExitCode == 0, look.Output + look.Error);
        Assert.Contains("Hand-back: ok, its record holds this worktree's state (unit u9).", look.Output);
        Assert.DoesNotContain("does not hold", look.Output);
    }

    [Fact]
    public void No_hand_back_passes_the_gate_only_with_a_why_and_says_it()
    {
        using var repository = Repository();
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "n.txt", "new\n");

        var blank = Gated(repository.Path, worktree, "-NoHandBack", "  ");
        var passed = Gated(repository.Path, worktree, "-NoHandBack", "the hand-back came after the work");

        Assert.Equal(2, blank.ExitCode);
        Assert.Contains("Give the why with it: -NoHandBack", blank.Output);
        Assert.True(passed.ExitCode == 0, passed.Output + passed.Error);
        Assert.Contains("Hand-back passed over (no record), by -NoHandBack: the hand-back came after the work. The why is kept in the record of brings.", passed.Output);
        Assert.Equal("A  n.txt\n", Status(repository.Path));
    }

    /// <summary>tools/intake.ps1 of the made-up repository, run with the arguments given.</summary>
    private static ProcessResult Intake(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository, "tools", "intake.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "intake.ps1 did not end");
        return result;
    }

    /// <summary>
    /// The intake (the maintainer's words of 2026-12-27): a worktree whose report has a note beside it with no answer
    /// brings nothing (exit 2, the note named), -NoHandBack passing none of it; -Unanswered with no why is a usage
    /// error, and with a why it passes, kept in the record of brings; -Look says it and refuses nothing; once the
    /// note is answered by tools/intake.ps1 -Answer the look says each has its answer.
    /// </summary>
    [Fact]
    public void A_flag_or_note_not_answered_brings_nothing_until_it_is_answered_or_passed_with_why()
    {
        using var repository = Repository(Tool("tracking-lines.ps1"), Tool("bring-record.ps1"), Tool("intake.ps1"));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "n.txt", "new\n");
        Write(folder.Path, "reports/u9.md", "# Report\n");
        Write(folder.Path, "reports/u9.frictions.jsonl", "{\"time\":\"2026-12-27T09:00:00Z\",\"unit\":\"u9\",\"agent\":\"agent-x\",\"kind\":\"related\",\"item\":\"the page of what a change touches\",\"words\":\"Unit u4 changes the same script\",\"steps\":\"\"}\n");
        var report = Path.Combine(folder.Path, "reports", "u9.md");
        HandBackRecord(repository.Path, worktree, "ok", report: report);

        var refused = Gated(repository.Path, worktree, "-Item", "the intake");
        var passedOver = Gated(repository.Path, worktree, "-Item", "the intake", "-NoHandBack", "a why that passes the gate alone");
        var blank = Gated(repository.Path, worktree, "-Unanswered", "  ");
        var look = Gated(repository.Path, worktree, "-Look");

        const string Named = "Unanswered: 1. Note by agent-x, related to the item 'the page of what a change touches': Unit u4 changes the same script.";
        Assert.Equal(2, refused.ExitCode);
        Assert.Contains("Nothing brought: the flags and notes beside the report of builder are not all answered (tools\\intake.ps1 -Answered):", refused.Output);
        Assert.Contains(Named, refused.Output);
        Assert.Equal(2, passedOver.ExitCode);
        Assert.Contains(Named, passedOver.Output);
        Assert.Equal(2, blank.ExitCode);
        Assert.Contains("Give the why with it: -Unanswered", blank.Output);
        Assert.True(look.ExitCode == 0, look.Output + look.Error);
        Assert.Contains("Flags and notes: not all answered; a bring refuses it unless -Unanswered '<why>' is given:", look.Output);
        Assert.Equal("", Status(repository.Path));
        Assert.Equal("1", Commits(worktree));

        var unanswered = Gated(repository.Path, worktree, "-Item", "the intake", "-Unanswered", "the note is on the item already");

        Assert.True(unanswered.ExitCode == 0, unanswered.Output + unanswered.Error);
        Assert.Contains("Flags and notes not all answered, passed by -Unanswered: the note is on the item already. The why is kept in the record of brings.", unanswered.Output);
        Assert.Equal("A  n.txt\n", Status(repository.Path));
        var entry = Assert.Single(File.ReadAllLines(Path.Combine(repository.Path, ".git", "axkit-brought.json")), line => line.Contains("\"worktree\"", StringComparison.Ordinal));
        Assert.EndsWith("\"settled\": \"here\", \"unanswered\": \"the note is on the item already\"}", entry);

        var answered = Intake(repository.Path, "u9", "-Report", report, "-Answer", "1", "-Item", "the page of what a change touches");
        var lookAnswered = Gated(repository.Path, worktree, "-Look");

        Assert.True(answered.ExitCode == 0, answered.Output + answered.Error);
        Assert.Contains("Flags and notes: each has its answer (tools\\intake.ps1).", lookAnswered.Output);
        Assert.DoesNotContain("not all answered", lookAnswered.Output);
    }

    /// <summary>
    /// A bring with -NoHandBack has no hand-back record, and still meets the intake: the unit file whose worktree field
    /// is this worktree (in the work folder) names the unit, its report is at reports\&lt;unit&gt;.md, and a flag with no
    /// answer there brings nothing. With no frictions file beside the report there is no gate.
    /// </summary>
    [Fact]
    public void A_bring_without_a_hand_back_record_finds_the_report_by_the_unit_file_and_meets_the_intake()
    {
        using var repository = Repository(Tool("tracking-lines.ps1"), Tool("bring-record.ps1"), Tool("intake.ps1"));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "n.txt", "new\n");
        var work = Path.Combine(folder.Path, "work");
        Write(work, "units/u9.json", "{ \"unit\": \"u9\", \"worktree\": \"builder\" }\n");
        Write(work, "reports/u9.md", "# Report\n");

        var noFrictions = Bring(repository, worktree, "-Look", "-WorkFolder", work);
        Write(work, "reports/u9.frictions.jsonl", "{\"time\":\"2026-12-27T09:00:00Z\",\"unit\":\"u9\",\"agent\":\"agent-x\",\"kind\":\"related\",\"item\":\"the page of what a change touches\",\"words\":\"Unit u4 changes the same script\",\"steps\":\"\"}\n");
        var refused = Bring(repository, worktree, "-Item", "the intake", "-WorkFolder", work);

        Assert.True(noFrictions.ExitCode == 0, noFrictions.Output + noFrictions.Error);
        Assert.DoesNotContain("Flags and notes", noFrictions.Output);
        Assert.Equal(2, refused.ExitCode);
        Assert.Contains("Nothing brought: the flags and notes beside the report of builder are not all answered (tools\\intake.ps1 -Answered):", refused.Output);
        Assert.Contains("Unanswered: 1. Note by agent-x, related to the item 'the page of what a change touches': Unit u4 changes the same script.", refused.Output);
        Assert.Equal("", Status(repository.Path));
        Assert.Equal("1", Commits(worktree));
    }

    /// <summary>
    /// A bring with no hand-back record finds its unit from the queue's record: the entry of the list "builds" taken
    /// with this worktree, the one taken last when an earlier unit's entry names it too, and a flag with no answer
    /// beside that unit's report brings nothing. An entry taken with another worktree is no gate.
    /// </summary>
    [Fact]
    public void A_bring_without_a_hand_back_record_finds_the_unit_the_queue_gave_this_worktree()
    {
        using var repository = Repository([.. new[] { "intake.ps1", "wave.ps1", "siblings.ps1", "tracking-lines.ps1", "bring-record.ps1", "items.ps1", "test-slot.ps1" }.Select(Tool)]);
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "n.txt", "new\n");
        var work = Path.Combine(folder.Path, "work");
        var lists = Path.Combine(folder.Path, "builds");
        Write(work, "reports/u9.md", "# Report\n");
        Write(work, "reports/u9.frictions.jsonl", "{\"time\":\"2026-12-27T09:00:00Z\",\"unit\":\"u9\",\"agent\":\"agent-x\",\"kind\":\"related\",\"item\":\"the page of what a change touches\",\"words\":\"Unit u4 changes the same script\",\"steps\":\"\"}\n");
        void Taken(string unit, string tree, string at) => Write(lists, unit + ".json",
            "{ \"schema\": \"list.json\", \"Title\": \"" + unit + "\", \"Unit\": \"" + unit + "\", \"Worktree\": \"" + tree.Replace("\\", "\\\\", StringComparison.Ordinal)
            + "\", \"Taken by\": \"agent-x\", \"Taken at\": \"" + at + "\" }\n");

        Taken("u9", Path.Combine(folder.Path, "another"), "2026-12-27T08:00:00Z");
        var other = Bring(repository, worktree, "-Look", "-WorkFolder", work, "-Lists", lists);
        Taken("u8", worktree, "2026-12-26T08:00:00Z");
        Taken("u9", worktree, "2026-12-27T08:00:00Z");
        var refused = Bring(repository, worktree, "-Item", "the intake", "-WorkFolder", work, "-Lists", lists);

        Assert.True(other.ExitCode == 0, other.Output + other.Error);
        Assert.DoesNotContain("Flags and notes", other.Output);
        Assert.Equal(2, refused.ExitCode);
        Assert.Contains("Nothing brought: the flags and notes beside the report of builder are not all answered (tools\\intake.ps1 -Answered):", refused.Output);
        Assert.Contains("Unanswered: 1. Note by agent-x, related to the item 'the page of what a change touches': Unit u4 changes the same script.", refused.Output);
        Assert.Equal("", Status(repository.Path));
        Assert.Equal("1", Commits(worktree));
    }

    /// <summary>
    /// -Look names each changed line of the worktree that holds a security rule or an outside call, with its file, and
    /// says commit.ps1 will ask for -SecondReader; a worktree with no such line has no such naming.
    /// </summary>
    [Fact]
    public void Look_names_the_changed_lines_that_hold_a_security_rule_or_an_outside_call_and_the_second_reader()
    {
        using var repository = Repository(("src/Old.cs", "class Old { }\n"));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "src/Old.cs", "class Old { }\n// Outside call, network, a server:\n");
        Write(worktree, "src/New.cs", "class New { }\n// Security rule SR-4: nothing\n");
        Write(worktree, "plain.txt", "about outside calls and security rules\n");

        var named = Bring(repository, worktree, "-Look");
        var quietFolder = Worktree(repository, "quiet");
        using var __ = quietFolder.Folder;
        Write(quietFolder.Path, "plain.txt", "about outside calls and security rules\n");
        var quiet = Bring(repository, quietFolder.Path, "-Look");

        Assert.True(named.ExitCode == 0, named.Output + named.Error);
        Assert.Contains("What the commit will meet:", named.Output);
        Assert.Contains("2 changed line(s) hold a security rule or an outside call; commit.ps1 will ask for -SecondReader", named.Output);
        Assert.Contains("src/Old.cs: // Outside call, network, a server:", named.Output);
        Assert.Contains("src/New.cs: // Security rule SR-4: nothing", named.Output);
        Assert.DoesNotContain("plain.txt:", named.Output);
        Assert.True(quiet.ExitCode == 0, quiet.Output + quiet.Error);
        Assert.DoesNotContain("-SecondReader", quiet.Output);
    }

    /// <summary>
    /// A checkout that holds only the passes a run of the windows recorded (the file AxAutomate's RecordRun names, read
    /// from its source) is told the one commit that frees it, with its body written; with any other change beside it,
    /// the refusal is the general one.
    /// </summary>
    [Fact]
    public void A_checkout_dirty_only_with_the_runs_record_is_told_the_one_commit_that_frees_it()
    {
        using var repository = Repository(
            ("tools/AxAutomate/RecordRun.cs", File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "AxAutomate", "RecordRun.cs"))),
            ("docs/axKit/workflow-record.json", "{}\n"));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "n.txt", "new\n");
        Write(repository.Path, "docs/axKit/workflow-record.json", "{ \"passes\": 1 }\n");

        var recorded = Bring(repository, worktree);
        Write(repository.Path, "a.txt", "changed here\n");
        var mixed = Bring(repository, worktree);

        Assert.Equal(2, recorded.ExitCode);
        Assert.Contains("Nothing brought: this checkout holds only the passes a run of the windows recorded (docs/axKit/workflow-record.json). The one commit that frees it (its body written): "
            + ".\\tools\\commit.ps1 -Subject 'axKit: the window passes recorded' -BodyFile \"$env:TEMP\\axkit-work\\bring-passes-body-", recorded.Output);
        Assert.Contains("\" -ItemNone 'the window passes a run recorded' -Paths docs/axKit/workflow-record.json -By 'Claude <the model of this session>'", recorded.Output);
        var leaf = System.Text.RegularExpressions.Regex.Match(recorded.Output ?? string.Empty, @"bring-passes-body-[0-9-]+\.txt").Value;
        var body = Path.Combine(Path.GetTempPath(), "axkit-work", leaf);
        Assert.True(File.Exists(body), "no body file: " + recorded.Output);
        Assert.Contains("docs/axKit/workflow-record.json", File.ReadAllText(body));
        File.Delete(body);
        Assert.Equal(2, mixed.ExitCode);
        Assert.Contains("Nothing brought: this checkout holds 2 change(s) of its own. Commit them first.", mixed.Output);
        Assert.Equal("1", Commits(worktree));
    }

    /// <summary>
    /// -Look names each file this checkout changed since the work's base, marked where the work changes it too, and
    /// for each other worktree not yet brought the files it changes that this work changes too: a worktree the record
    /// of brings holds at its commit, and one that shares no file, are not named.
    /// </summary>
    [Fact]
    public void Look_names_the_files_changed_here_since_the_base_and_those_another_worktree_not_yet_brought_changes_too()
    {
        using var repository = Repository(Tool("tracking-lines.ps1"), Tool("bring-record.ps1"));
        var (folder, worktree) = Worktree(repository);
        using var _ = folder;
        Write(worktree, "a.txt", "plain, from the builder\n");
        Write(worktree, "n.txt", "new\n");
        var (otherFolder, other) = Worktree(repository, "other");
        using var _other = otherFolder;
        Commit(other, "Other work", ("a.txt", "plain, from the other\n"));
        Write(other, "n.txt", "new there too\n");
        Write(other, "o.txt", "its own\n");
        var (doneFolder, done) = Worktree(repository, "done");
        using var _done = doneFolder;
        Commit(done, "Done work", ("n.txt", "brought already\n"));
        var (aloneFolder, alone) = Worktree(repository, "alone");
        using var _alone = aloneFolder;
        Write(alone, "z.txt", "nothing shared\n");
        var doneHead = Git(done, "rev-parse", "HEAD").Printed.Trim();
        File.WriteAllText(Path.Combine(repository.Path, ".git", "axkit-brought.json"),
            "{\n  \"about\": \"The brings.\",\n  \"brought\": [\n    {\"worktree\": \"done\", \"stood\": \"s\", \"head\": \"" + doneHead + "\", \"time\": \"2026-12-25T10:00:00+01:00\", \"item\": \"done\", \"settled\": \"here\"}\n  ]\n}\n");
        var baseCommit = Git(repository.Path, "rev-parse", "HEAD").Printed.Trim();
        Commit(repository.Path, "Here", ("a.txt", "plain, from here\n"), ("h.txt", "here alone\n"));

        var look = Gated(repository.Path, worktree, "-Look");

        Assert.True(look.ExitCode == 0, look.Output + look.Error);
        var printed = look.Printed.ReplaceLineEndings("\n");
        Assert.Contains("Hand-back: does not hold (no record): ", printed);
        Assert.Contains(@"a bring refuses it. The one command that mends it, from the root of the worktree builder: .\tools\hand-back.ps1 -Unit <unit> -Report <report file>", printed);
        Assert.Contains("Changed here since the work's base " + baseCommit[..8] + ": 2 file(s).\n  a.txt (the work changes it too)\n  h.txt\n", printed);
        Assert.Contains("Worktrees not yet brought that change files this work changes:\n  other: a.txt, n.txt\n", printed);
        Assert.DoesNotContain("  done:", printed);
        Assert.DoesNotContain("alone", printed);
        Assert.Equal("1", Commits(worktree));
    }
}
