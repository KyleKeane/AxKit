using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The test proofs (<c>tools/test-proofs.ps1</c>, the rule tests-real), run by Windows PowerShell in a repository of
/// the test's own with the real script and the helpers it reads (<c>tools/planted-faults.ps1</c> holds the finds), a
/// test project of one class and a source it holds: the table is held to its form, its tests and its faults' files; a
/// test method added or changed without its entry is named; a class extended without a counterexample, and a test that
/// asserts nothing or literals alone, is refused; an entry whose fault lies under tests/ is refused before anything is
/// copied; and the classes without any proof are counted (the maintainer, 2026-12-26: "we need to avoid allowing tests
/// that are put in just to get approval").
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "tests-real")]
public sealed class TestProofsScriptTests
{
    private const string RecordFile = "docs/axKit/test-proofs.json";

    private const string TestsFile = "tests/Some.Tests/SomeTests.cs";

    private const string OtherFile = "tests/Some.Tests/OtherTests.cs";

    /// <summary>The source the stand-in test holds.</summary>
    private const string Source = """
        namespace Some;

        public static class Calc
        {
            public static int Add(int a, int b) => a + b;
        }
        """;

    /// <summary>The stand-in test project's one class, with its one case and its counterexample.</summary>
    private const string OneCase = """
        namespace Some;

        public sealed class SomeTests
        {
            [Fact]
            public void Adds_two_and_two()
            {
                Assert.Equal(4, Calc.Add(2, 2));
                Assert.NotEqual(5, Calc.Add(2, 2));
            }
        }
        """;

    /// <summary>The same class with a second case.</summary>
    private const string TwoCases = """
        namespace Some;

        public sealed class SomeTests
        {
            [Fact]
            public void Adds_two_and_two()
            {
                Assert.Equal(4, Calc.Add(2, 2));
                Assert.NotEqual(5, Calc.Add(2, 2));
            }

            [Fact]
            public void Adds_nothing_to_one()
            {
                Assert.Equal(1, Calc.Add(1, 0));
            }
        }
        """;

    /// <summary>The one case after a helper whose body has a line of a dictionary's initializer, which starts with a bracket and is no attribute.</summary>
    private const string CaseAfterAnIndexLine = """
        namespace Some;

        public sealed class SomeTests
        {
            private static Dictionary<string, string> Fields() => new()
            {
                ["class"] = "ordinary",
            };

            [Fact]
            public void Adds_two_and_two()
            {
                Assert.Equal(4, Calc.Add(2, 2));
                Assert.NotEqual(5, Calc.Add(2, 2));
            }
        }
        """;

    /// <summary>A new class whose one case holds and nothing refuses.</summary>
    private const string OtherHoldingOnly = """
        namespace Some;

        public sealed class OtherTests
        {
            [Fact]
            public void Adds_three_and_three()
            {
                Assert.Equal(6, Calc.Add(3, 3));
            }
        }
        """;

    /// <summary>The same class with its counterexample.</summary>
    private const string OtherWithCounterexample = """
        namespace Some;

        public sealed class OtherTests
        {
            [Fact]
            public void Adds_three_and_three()
            {
                Assert.Equal(6, Calc.Add(3, 3));
            }

            [Fact]
            public void Does_not_add_three_and_three_to_seven()
            {
                Assert.NotEqual(7, Calc.Add(3, 3));
            }
        }
        """;

    /// <summary>The class with one case that holds, saying why it has no counterexample.</summary>
    private const string OtherSayingWhy = """
        namespace Some;

        // No counterexample: a sum of two numbers has no refusing side in this stand-in.
        public sealed class OtherTests
        {
            [Fact]
            public void Adds_three_and_three()
            {
                Assert.Equal(6, Calc.Add(3, 3));
            }
        }
        """;

    /// <summary>A class whose cases assert nothing, literals alone, and the code's answer.</summary>
    private const string OtherWeakCases = """
        namespace Some;

        // No counterexample: the methods alone are judged in this stand-in.
        public sealed class OtherTests
        {
            [Fact]
            public void Says_nothing()
            {
                var sum = Calc.Add(1, 1);
            }

            [Fact]
            public void Says_what_it_knows()
            {
                Assert.True(true);
                Assert.Equal(2, 2);
            }

            [Fact]
            public void Says_the_sum()
            {
                Assert.Equal(2, Calc.Add(1, 1));
            }
        }
        """;

    private const string WholeEntry =
        """{ "kind": "fixed", "test": "Some.Tests/SomeTests.Adds_two_and_two", "fault": [{ "file": "src/Calc.cs", "find": "a + b", "put": "a - b" }], "build": true, "why": "a sum that subtracts breaks what the test claims" }""";

    private const string NothingEntry =
        """{ "kind": "fixed", "test": "Some.Tests/SomeTests.Adds_nothing_to_one", "fault": [{ "file": "src/Calc.cs", "find": "a + b", "put": "a * b" }], "build": true, "why": "a sum that multiplies gives nothing for one and nothing" }""";

    private const string UnderTestsEntry =
        """{ "kind": "fixed", "test": "Some.Tests/SomeTests.Adds_two_and_two", "fault": [{ "file": "tests/Some.Tests/SomeTests.cs", "find": "Assert.Equal(4", "put": "Assert.Equal(5" }], "why": "a test changed to fail proves nothing" }""";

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

    private static string Record(params string[] entries) =>
        "{\n  \"about\": \"The test proofs of a test.\",\n  \"entries\": [\n    " + string.Join(",\n    ", entries) + "\n  ]\n}\n";

    /// <summary>A repository on main with one commit: the script and its helpers, the source, the test class given and the table of the given entries.</summary>
    private static TempFolder Repository(string tests, params string[] entries)
    {
        var repository = new TempFolder("test-proofs");
        Assert.Equal(0, Git(repository.Path, "init", "-q", "-b", "main").ExitCode);
        Git(repository.Path, "config", "user.name", "test");
        Git(repository.Path, "config", "user.email", "test");
        Git(repository.Path, "config", "core.autocrlf", "false");
        var tools = Path.Combine(SourceTexts.RepositoryRoot(), "tools");
        foreach (var real in new[] { "test-proofs.ps1", "planted-faults.ps1", "ordinal.ps1", "hand-back-record.ps1", "run-folder.ps1", "test-slot.ps1" })
        {
            repository.File("tools/" + real, File.ReadAllText(Path.Combine(tools, real)));
        }

        repository.File("src/Calc.cs", Source);
        repository.File("tests/Some.Tests/Some.Tests.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />\n");
        repository.File(TestsFile, tests);
        repository.File(RecordFile, Record(entries));
        Assert.Equal(0, Git(repository.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The first commit").ExitCode);
        return repository;
    }

    private static ProcessResult Proofs(TempFolder repository, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = repository.Path };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", "test-proofs.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "test-proofs.ps1 did not end");
        return result;
    }

    private static string LastLine(ProcessResult result) => result.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n')[^1];

    [Fact]
    public void Check_holds_a_record_in_form_and_refuses_a_fault_under_tests()
    {
        using var whole = Repository(OneCase, WholeEntry);
        using var under = Repository(OneCase, UnderTestsEntry);

        var held = Proofs(whole, "-Check");
        var refused = Proofs(under, "-Check");

        Assert.True(held.ExitCode == 0, held.Printed + held.Error);
        Assert.Equal("test-proofs.json holds: 1 entries, 1 test methods named, every fault outside tests/ and every find in its file.", LastLine(held));
        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("entry 1 (Some.Tests/SomeTests.Adds_two_and_two) plants its fault in tests/Some.Tests/SomeTests.cs, under tests/", refused.Printed);
        Assert.Equal("test-proofs.json does not hold: 1 thing(s) to correct.", LastLine(refused));
    }

    /// <summary>
    /// A fault in code is built (the friction review of 2026-12-26: an entry whose fault was in a .cs file passed with
    /// its fault planted, since the test project was not built again): an entry whose fault lies in a .cs or a .csproj
    /// file and lacks "build": true is refused, the line saying what to add; with it the same entry holds.
    /// </summary>
    [Fact]
    public void Check_refuses_a_fault_in_code_without_build_and_says_what_to_add()
    {
        using var without = Repository(OneCase, WholeEntry.Replace(", \"build\": true", string.Empty, StringComparison.Ordinal));
        using var built = Repository(OneCase, WholeEntry);

        var refused = Proofs(without, "-Check");
        var held = Proofs(built, "-Check");

        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("entry 1 (Some.Tests/SomeTests.Adds_two_and_two) plants its fault in code (src/Calc.cs) without \"build\": true: add \"build\": true to the entry, so that the test project is built again with the fault in it.", refused.Printed);
        Assert.Equal("test-proofs.json does not hold: 1 thing(s) to correct.", LastLine(refused));
        Assert.True(held.ExitCode == 0, held.Printed + held.Error);
        Assert.DoesNotContain("without \"build\": true", held.Printed);
    }

    [Fact]
    public void Check_refuses_a_test_that_is_no_test_method()
    {
        using var repository = Repository(OneCase, WholeEntry.Replace("Adds_two_and_two", "Adds_what_was_never_written", StringComparison.Ordinal));

        var result = Proofs(repository, "-Check");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("names Some.Tests/SomeTests.Adds_what_was_never_written, which is no [Fact] or [Theory] method of SomeTests in tests\\Some.Tests.", result.Printed);
    }

    [Fact]
    public void Check_sees_a_test_after_a_line_that_starts_with_a_bracket_and_is_no_attribute()
    {
        using var repository = Repository(CaseAfterAnIndexLine, WholeEntry);

        var result = Proofs(repository, "-Check");

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.DoesNotContain("which is no [Fact] or [Theory] method", result.Printed);
    }

    [Fact]
    public void Check_refuses_an_entry_written_twice()
    {
        using var repository = Repository(OneCase, WholeEntry, WholeEntry);

        var result = Proofs(repository, "-Check");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("entry 2 (Some.Tests/SomeTests.Adds_two_and_two) is written twice: entry 1 names the same tests with the same fault.", result.Printed);
    }

    [Fact]
    public void Check_refuses_a_find_its_file_does_not_hold()
    {
        using var repository = Repository(OneCase, WholeEntry.Replace("\"find\": \"a + b\"", "\"find\": \"a * b\"", StringComparison.Ordinal));

        var result = Proofs(repository, "-Check");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("finds in src/Calc.cs a text it no longer holds, 'a * b'", result.Printed);
        Assert.DoesNotContain("test-proofs.json holds", result.Printed);
    }

    [Fact]
    public void Changed_names_a_new_test_method_without_its_entry_and_passes_once_it_has_one()
    {
        using var repository = Repository(OneCase, WholeEntry);
        repository.File(TestsFile, TwoCases);

        var without = Proofs(repository, "-Changed");
        repository.File(RecordFile, Record(WholeEntry, WholeEntry.Replace("Adds_two_and_two", "Adds_nothing_to_one", StringComparison.Ordinal)));
        var with = Proofs(repository, "-Changed");

        Assert.Equal(1, without.ExitCode);
        Assert.Contains("new: Some.Tests/SomeTests.Adds_nothing_to_one: no entry of test-proofs.json names it.", without.Printed);
        Assert.DoesNotContain("Adds_two_and_two", without.Printed);
        Assert.True(with.ExitCode == 0, with.Printed + with.Error);
        Assert.Contains("new: Some.Tests/SomeTests.Adds_nothing_to_one: an entry of test-proofs.json names it.", with.Printed);
        Assert.EndsWith("1 test method(s) added or changed since " + Git(repository.Path, "rev-parse", "HEAD").Printed.Trim()[..8] + ", 0 without an entry in test-proofs.json.", LastLine(with));
    }

    [Fact]
    public void Changed_names_a_method_whose_text_changed_and_not_one_left_as_it_was()
    {
        using var repository = Repository(TwoCases, WholeEntry);
        repository.File(TestsFile, TwoCases.Replace("Assert.Equal(4, Calc.Add(2, 2));", "Assert.Equal(4, Calc.Add(3, 1));", StringComparison.Ordinal));

        var result = Proofs(repository, "-Changed");

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains("changed: Some.Tests/SomeTests.Adds_two_and_two: an entry of test-proofs.json names it.", result.Printed);
        Assert.DoesNotContain("Adds_nothing_to_one", result.Printed);
    }

    [Fact]
    public void Counter_refuses_a_new_class_without_a_refusing_case_and_takes_it_with_one()
    {
        using var repository = Repository(OneCase, WholeEntry);
        repository.File(OtherFile, OtherHoldingOnly);

        var refused = Proofs(repository, "-Counter");
        repository.File(OtherFile, OtherWithCounterexample);
        var taken = Proofs(repository, "-Counter");

        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("refused: class Some.Tests/OtherTests: none of its 1 new case(s) holds a counterexample", refused.Printed);
        Assert.True(taken.ExitCode == 0, taken.Printed + taken.Error);
        Assert.Contains("ok: class Some.Tests/OtherTests: its new cases hold a counterexample (Does_not_add_three_and_three_to_seven).", taken.Printed);
        Assert.DoesNotContain("refused:", taken.Printed);
    }

    [Fact]
    public void Counter_takes_a_class_that_says_why_it_has_no_counterexample()
    {
        using var repository = Repository(OneCase, WholeEntry);
        repository.File(OtherFile, OtherSayingWhy);

        var said = Proofs(repository, "-Counter");

        Assert.True(said.ExitCode == 0, said.Printed + said.Error);
        Assert.Contains("ok: class Some.Tests/OtherTests: no counterexample, and it says why: a sum of two numbers has no refusing side in this stand-in.", said.Printed);
        Assert.DoesNotContain("refused:", said.Printed);
    }

    [Fact]
    public void Counter_refuses_a_method_that_asserts_nothing_or_compares_literals_alone()
    {
        using var repository = Repository(OneCase, WholeEntry);
        repository.File(OtherFile, OtherWeakCases);

        var result = Proofs(repository, "-Counter");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("refused: Some.Tests/OtherTests.Says_nothing asserts nothing", result.Printed);
        Assert.Contains("refused: Some.Tests/OtherTests.Says_what_it_knows compares literals alone", result.Printed);
        Assert.DoesNotContain("Says_the_sum", result.Printed);
    }

    [Fact]
    public void Try_refuses_an_entry_whose_fault_lies_under_tests_before_anything_is_copied()
    {
        using var repository = Repository(OneCase, WholeEntry);
        using var given = new TempFolder("test-proofs-try");
        var entries = given.File("proofs.json", Record(UnderTestsEntry));

        var result = Proofs(repository, "-Try", entries);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("plants its fault in tests/Some.Tests/SomeTests.cs, under tests/", result.Printed);
        Assert.Contains("test-proofs: not tried, 1 thing(s) to correct in the entries of", result.Printed);
        Assert.DoesNotContain("Copying the repository", result.Printed);
    }

    /// <summary>
    /// A proof tried before the hand-back (u38): -TryNew chooses the set tools/hand-back.ps1 tries, each entry the base's
    /// table does not hold word for word and each entry that names a test method the work changed, and no entry left as
    /// it was over a test left as it was; then tries them as -Try does, an entry whose fault lies under tests/ refused
    /// before anything is copied.
    /// </summary>
    [Fact]
    public void TryNew_chooses_the_entries_the_work_added_and_those_of_its_changed_tests_and_no_other()
    {
        using var repository = Repository(TwoCases, WholeEntry, NothingEntry);
        repository.File(TestsFile, TwoCases.Replace("Assert.Equal(4, Calc.Add(2, 2));", "Assert.Equal(4, Calc.Add(3, 1));", StringComparison.Ordinal));
        repository.File(RecordFile, Record(WholeEntry, NothingEntry, UnderTestsEntry));

        var result = Proofs(repository, "-TryNew");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("try: Some.Tests/SomeTests.Adds_two_and_two: names a test the work added or changed", result.Printed);
        Assert.Contains("try: Some.Tests/SomeTests.Adds_two_and_two: added or changed", result.Printed);
        Assert.DoesNotContain("try: Some.Tests/SomeTests.Adds_nothing_to_one", result.Printed);
        Assert.Contains("plants its fault in tests/Some.Tests/SomeTests.cs, under tests/", result.Printed);
        Assert.Contains("test-proofs: not tried, 1 thing(s) to correct in the entries of the 2 entries of test-proofs.json added or changed since", result.Printed);
        Assert.DoesNotContain("Copying the repository", result.Printed);
    }

    /// <summary>-TryNew tries nothing for a work that added no entry and changed no test; -Base names an older base, and what was added since it is chosen.</summary>
    [Fact]
    public void TryNew_tries_nothing_when_the_work_added_no_entry_and_changed_no_test_and_takes_an_older_base()
    {
        using var repository = Repository(OneCase, WholeEntry);
        var first = Git(repository.Path, "rev-parse", "HEAD").Printed.Trim();
        repository.File(RecordFile, Record(WholeEntry, UnderTestsEntry));
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-a", "-m", "The second commit").ExitCode);
        var second = Git(repository.Path, "rev-parse", "HEAD").Printed.Trim();

        var nothing = Proofs(repository, "-TryNew");
        var since = Proofs(repository, "-TryNew", "-Base", first);

        Assert.True(nothing.ExitCode == 0, nothing.Printed + nothing.Error);
        Assert.Equal($"test-proofs: nothing to try since {second[..8]}: no entry of test-proofs.json was added or changed, and none names a test method the work added or changed.", LastLine(nothing));
        Assert.DoesNotContain("try:", nothing.Printed);
        Assert.Equal(1, since.ExitCode);
        Assert.Contains("try: Some.Tests/SomeTests.Adds_two_and_two: added or changed", since.Printed);
        Assert.Contains($"the 1 entries of test-proofs.json added or changed since {first[..8]}", since.Printed);
    }

    /// <summary>
    /// -TryNew tries nothing it cannot read (u41 reading 1, findings 2 and 4): a base that is no commit would count every
    /// entry as new, and a table that does not read would be taken for one with nothing to try; each is refused with exit
    /// 2 and says why, while the same repository with a base that is a commit has nothing to try.
    /// </summary>
    [Fact]
    public void TryNew_refuses_a_base_that_is_no_commit_and_a_table_that_does_not_read()
    {
        using var repository = Repository(OneCase, UnderTestsEntry);
        const string NoCommit = "0123456789abcdef0123456789abcdef01234567";

        var noBase = Proofs(repository, "-TryNew", "-Base", NoCommit);
        var head = Proofs(repository, "-TryNew", "-Base", "HEAD");
        repository.File(RecordFile, "{ \"entries\": [ not json");
        var unread = Proofs(repository, "-TryNew");

        Assert.Equal(2, noBase.ExitCode);
        Assert.Equal($"test-proofs: not tried: the base {NoCommit} is no commit of this repository.", LastLine(noBase));
        Assert.DoesNotContain("try:", noBase.Printed);
        Assert.True(head.ExitCode == 0, head.Printed + head.Error);
        Assert.StartsWith("test-proofs: nothing to try since ", LastLine(head));
        Assert.Equal(2, unread.ExitCode);
        Assert.Contains("test-proofs: not tried: test-proofs.json does not read: ", unread.Printed);
        Assert.DoesNotContain("nothing to try", unread.Printed);
    }

    /// <summary>A stand-in runner, in place of dotnet test: it fails when the value file does not say 4.</summary>
    private const string ValueRunner = "$here = Split-Path -Parent $MyInvocation.MyCommand.Path\n$said = (Get-Content -LiteralPath (Join-Path (Split-Path -Parent $here) 'src\\value.txt')) -join ''\nif ($said -ne '4') { exit 1 }\nexit 0\n";

    private static string FaultsFile(TempFolder given, string faults, string runner = "tools/value-runner.ps1") =>
        given.File("faults.json", "{ \"classes\": [], \"runner\": \"" + runner + "\", \"faults\": [" + faults + "] }");

    private static TempFolder RepositoryWithRunner()
    {
        var repository = Repository(OneCase, WholeEntry);
        repository.File("tools/value-runner.ps1", ValueRunner);
        repository.File("src/value.txt", "4\n");
        repository.File("src/other.txt", "unrelated\n");
        Assert.Equal(0, Git(repository.Path, "add", "-A").ExitCode);
        Assert.Equal(0, Git(repository.Path, "commit", "-q", "-m", "The runner").ExitCode);
        return repository;
    }

    /// <summary>
    /// A fault tried against classes, not one test method (-Against, u66): each fault planted alone in a copy and the
    /// tests run, killed when one fails and survived when every one passes, and the count said.
    /// </summary>
    [Fact]
    public void Against_names_a_fault_the_tests_fail_on_as_killed_and_one_they_pass_on_as_survived()
    {
        using var repository = RepositoryWithRunner();
        using var given = new TempFolder("test-proofs-against");
        var faults = FaultsFile(given, """{ "id": "m1", "fault": [{ "file": "src/value.txt", "find": "4", "put": "5" }] }, { "id": "m2", "fault": [{ "file": "src/other.txt", "find": "unrelated", "put": "related" }] }""");

        var result = Proofs(repository, "-Against", faults);

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains("killed: m1: ", result.Printed);
        Assert.Contains("survived: m2: every test passed with the fault planted", result.Printed);
        Assert.DoesNotContain("killed: m2", result.Printed);
        Assert.DoesNotContain("survived: m1", result.Printed);
        Assert.Equal("test-proofs: against 0 class(es): 1 killed, 1 survived, 0 not tried.", LastLine(result));
    }

    [Fact]
    public void Against_refuses_a_fault_under_tests_or_with_a_find_its_file_lacks_before_anything_is_copied()
    {
        using var repository = RepositoryWithRunner();
        using var given = new TempFolder("test-proofs-against");
        var faults = FaultsFile(given, """{ "id": "m1", "fault": [{ "file": "tests/Some.Tests/SomeTests.cs", "find": "Assert.Equal(4", "put": "Assert.Equal(5" }] }, { "id": "m2", "fault": [{ "file": "src/value.txt", "find": "nowhere", "put": "x" }] }""");

        var result = Proofs(repository, "-Against", faults);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("The fault m1 plants its fault in tests/Some.Tests/SomeTests.cs, under tests/", result.Printed);
        Assert.Contains("The fault m2 finds in src/value.txt a text it does not hold, 'nowhere'.", result.Printed);
        Assert.DoesNotContain("Copying the repository", result.Printed);
        Assert.DoesNotContain("killed:", result.Printed);
    }

    [Fact]
    public void Against_tries_nothing_when_the_tests_fail_without_a_fault_and_when_the_file_does_not_read()
    {
        using var repository = RepositoryWithRunner();
        repository.File("src/value.txt", "3\n");
        using var given = new TempFolder("test-proofs-against");
        var faults = FaultsFile(given, """{ "id": "m1", "fault": [{ "file": "src/value.txt", "find": "3", "put": "5" }] }""");
        var unread = given.File("unread.json", "{ \"faults\": [ not json");

        var failing = Proofs(repository, "-Against", faults);
        var broken = Proofs(repository, "-Against", unread);

        Assert.Equal(1, failing.ExitCode);
        Assert.Contains("test-proofs: not tried: the classes fail without a fault", failing.Printed);
        Assert.DoesNotContain("killed:", failing.Printed);
        Assert.DoesNotContain("survived:", failing.Printed);
        Assert.Equal(2, broken.ExitCode);
        Assert.Contains("does not read as JSON", broken.Printed);
    }

    [Fact]
    public void Inventory_names_each_class_without_a_proof_with_its_method_count()
    {
        using var repository = Repository(OneCase, WholeEntry);
        repository.File(OtherFile, OtherWithCounterexample);

        var result = Proofs(repository, "-Inventory");

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains("Some.Tests: 1 class(es) without any proof, 2 test method(s)", result.Printed);
        Assert.Contains("  OtherTests: 2", result.Printed);
        Assert.DoesNotContain("SomeTests:", result.Printed);
        Assert.Equal("test-proofs: 1 test classes and 2 test methods have no proof at all, of 2 classes and 3 methods.", LastLine(result));
    }

    /// <summary>A record of parameters alone over two lines, declared in a test class before its cases, holds no case:
    /// the cases stay the class's (CasesTests was read as "Case" until this case).</summary>
    private const string OtherWithRecord = """
        namespace Some;

        public sealed class OtherTests
        {
            private sealed record Row(string Id,
                string Thing);

            [Fact]
            public void Adds_three_and_three()
            {
                Assert.Equal(6, Calc.Add(3, 3));
                Assert.NotEqual(7, Calc.Add(3, 3));
            }
        }
        """;

    [Fact]
    public void Inventory_reads_a_record_of_parameters_over_two_lines_as_no_class_of_cases()
    {
        using var repository = Repository(OneCase, WholeEntry);
        repository.File(OtherFile, OtherWithRecord);

        var result = Proofs(repository, "-Inventory");

        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        Assert.Contains("  OtherTests: 1", result.Printed);
        Assert.DoesNotContain("  Row:", result.Printed);
    }
}
