using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/touches.ps1</c>, the page of what a change touches and owes, run by Windows PowerShell on this repository
/// (it reads and writes nothing else): for a shared file the tests to run are its own test project and the test
/// project of each app reached whose tests name the file's type. The case is the one that cost a red build of
/// <c>main</c> on 2026-12-19: the item window gained two fields, the page named the tests of axKit and axFile, and
/// GitHub's build failed in axPass's guard that every field of the window is placed (<c>PassWindowTests</c>), which
/// names <c>ItemForm</c> from another project.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "shared-tool")]
public sealed class TouchesScriptTests
{
    private static string[] Page(params string[] targets)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = SourceTexts.RepositoryRoot() };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "touches.ps1") }.Concat(targets))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "touches.ps1 did not end");
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        return [.. result.Printed.Split('\n').Select(line => line.Trim())];
    }

    [Fact]
    public void A_path_still_to_be_made_is_named_new_and_the_paths_on_disk_are_answered()
    {
        var page = Page(@"src\AxPass\NoSuchFileOfThisName.cs", @"src\AxPass\PassForm.cs");
        Assert.Contains(@"New, not on disk yet: src\AxPass\NoSuchFileOfThisName.cs; what it reaches is named once it exists", page);
        Assert.Contains(@"tests\AxPass.Tests", page);
    }

    [Fact]
    public void A_call_whose_paths_are_all_still_to_be_made_is_refused()
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = SourceTexts.RepositoryRoot() };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "touches.ps1"), @"src\AxPass\NoSuchFileOfThisName.cs", @"src\AxPass\NorThisOne.cs" })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "touches.ps1 did not end");
        Assert.Equal(1, result.ExitCode);
        Assert.Contains("is neither a path that exists nor an app", result.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("New, not on disk yet", result.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_change_to_the_item_window_owes_the_tests_of_an_app_whose_tests_name_it()
    {
        var page = Page(@"src\AxKit.Forms\ItemForm.cs");
        Assert.Contains(@"tests\AxKit.Tests", page);
        Assert.Contains(@"tests\AxPass.Tests", page);
        Assert.Contains("class PassWindowTests", page);
        // The line to run names them all: test.ps1 takes one project a run, the commit step several.
        Assert.Contains(page, line => line.StartsWith(@".\tools\commit.ps1", StringComparison.Ordinal) && line.Contains("AxKit", StringComparison.Ordinal) && line.Contains("AxPass", StringComparison.Ordinal));
    }

    [Fact]
    public void A_change_to_an_apps_own_file_owes_that_apps_tests_alone()
    {
        var page = Page(@"src\AxPass\PassForm.cs");
        Assert.Contains(@"tests\AxPass.Tests", page);
        Assert.DoesNotContain(page, line => line.StartsWith(@"tests\", StringComparison.Ordinal) && line != @"tests\AxPass.Tests");
    }

    [Fact]
    public void A_change_to_an_app_owes_a_hearing_of_its_scripts_that_only_nvda_can_run()
    {
        var folder = Path.Combine(SourceTexts.RepositoryRoot(), "tests", "nvda-scripts");
        var own = Directory.GetFiles(folder, "axList-*.txt").Select(Path.GetFileName).ToArray();
        Assert.NotEmpty(own);
        var page = Page("axList");
        foreach (var name in own)
        {
            Assert.Contains(page, line => line.Contains(@"tests\nvda-scripts\" + name, StringComparison.Ordinal) && line.Contains("NVDA", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void A_change_to_the_hotkey_window_reaches_an_app_with_a_second_window_of_that_type()
    {
        // components.json gives axTemplate its launcher as a "second type" of hotkey: the page follows the file.
        var page = Page(@"src\AxKit.Forms\HotkeyForm.cs");
        Assert.Contains(page, line => line.Contains("axTemplate", StringComparison.Ordinal) && line.Contains("reaches", StringComparison.Ordinal));
        Assert.Contains(@".\tools\run-scripts.ps1 tests\scripts\axTemplate", page);
    }

    /// <summary>
    /// A file only a slow class holds is named with that class and the line that runs it (2026-12-22: a change to
    /// tools/pages.ps1 failed PagesScriptTests on GitHub alone), and a file another project's ratchet lists by name is
    /// named with that class (2026-12-23: PictureText.cs and HandKeyTests of AxKit.Tests, unrun by axRead's tests).
    /// </summary>
    [Fact]
    public void A_file_a_slow_class_or_another_projects_ratchet_holds_is_named_with_the_line_that_runs_it()
    {
        var tool = Page(@"tools\pages.ps1");
        Assert.Contains("class PagesScriptTests (AxKit.Tests)", tool);
        Assert.Contains(tool, line => line.StartsWith(@".\test.ps1 AxKit -Class ", StringComparison.Ordinal) && line.Contains("PagesScriptTests", StringComparison.Ordinal));

        var picture = Page(@"src\AxRead.Core\PictureText.cs");
        // HandKeyTests names the file and walks every file of src: it stays owed, on the line of the classes that walk.
        Assert.Contains(picture, line => line.StartsWith("the classes of AxKit.Tests that read every file under src (", StringComparison.Ordinal) && line.Contains("HandKeyTests", StringComparison.Ordinal));
        Assert.Contains(picture, line => line.StartsWith(@".\test.ps1 AxKit", StringComparison.Ordinal));
        // A class named only inside a test's string (a planted source) is no class to run.
        Assert.DoesNotContain(picture, line => line.Contains("class KnownTests", StringComparison.Ordinal));
    }

    /// <summary>
    /// A class of another project that only names the file (a ratchet list, a text of the file) is counted in one line
    /// and neither named nor run: GitHub's build runs it at the push (the record of 2026-12-29, runs that name a class of
    /// the tools took 42.8 of 60.2 test hours). docs/axKit/commands.md is only named by AiDocumentationTests and NotesTests,
    /// and read by BriefScriptTests and GuardTests.
    /// </summary>
    [Fact]
    public void A_class_of_another_project_that_only_names_the_file_is_counted_and_not_run()
    {
        var page = Page(@"docs\axKit\commands.md");
        Assert.Contains(page, line => line.EndsWith("only name it: GitHub's build runs them at the push", StringComparison.Ordinal));
        Assert.DoesNotContain(page, line => line.Contains("AiDocumentationTests", StringComparison.Ordinal));
        // The classes that read the file keep their line.
        Assert.Contains(page, line => line.StartsWith(@".\test.ps1 AxKit -Class ", StringComparison.Ordinal) && line.Contains("BriefScriptTests", StringComparison.Ordinal));
    }

    /// <summary>
    /// A change to any file of src owes the classes of axKit's tests that read every file of src, though none of them
    /// names it, and a change to a test owes those that read every test (2026-12-23: a builder's new test made a temp
    /// folder TempFolderTests does not allow, and a rename failed CasesTests at the commit, each after the builder's own
    /// project's tests had passed). Where axKit's tests run already, as for a shared file, they are not named again.
    /// </summary>
    [Fact]
    public void A_change_owes_the_classes_of_another_project_that_read_every_file_of_its_folder()
    {
        var app = Page(@"src\AxPass\PassForm.cs");
        Assert.Contains(app, line => line.StartsWith("the classes of AxKit.Tests that read every file under src (", StringComparison.Ordinal)
            && line.Contains("CasesTests", StringComparison.Ordinal) && line.Contains("NotesTests", StringComparison.Ordinal) && line.Contains("KeyTests", StringComparison.Ordinal));
        Assert.Contains(@".\test.ps1 AxKit", app);
        Assert.DoesNotContain(app, line => line.Contains("TempFolderTests", StringComparison.Ordinal));

        var test = Page(@"tests\AxPass.Tests\PassTests.cs");
        Assert.Contains(test, line => line.StartsWith("the classes of AxKit.Tests that read every file under tests (", StringComparison.Ordinal)
            && line.Contains("TempFolderTests", StringComparison.Ordinal) && line.Contains("PoolWaitTests", StringComparison.Ordinal));
        Assert.DoesNotContain(test, line => line.Contains("CasesTests", StringComparison.Ordinal));

        var shared = Page(@"src\AxKit.Core\ToolDoor.cs");
        Assert.DoesNotContain(shared, line => line.StartsWith("the classes of AxKit.Tests that read", StringComparison.Ordinal));
    }

    /// <summary>
    /// A class named inside a string of a test file (a stand-in source a test builds: a raw string, a verbatim string,
    /// an ordinary string) is no class: the page asked for NewTests, OtherTests and SomeTests, which are not there
    /// (2026-12-26). A stand-in test file that declares one real class, named after the type asked for, and holds each
    /// kind of string with a class in it: the page names the real class alone.
    /// </summary>
    [Fact]
    public void A_class_written_inside_a_string_of_a_test_file_is_not_named_and_a_real_class_is()
    {
        var path = Path.Combine(SourceTexts.RepositoryRoot(), "tests", "AxKit.Tests", "AiCautionStandInTouchesFile.cs");
        var quotes = new string('"', 3);
        var source = string.Join(
            "\n",
            "public sealed class AiCautionStandInTests",
            "{",
            "    private const string Raw = " + quotes,
            "public class SomeRawTests",
            "{",
            "}",
            "    " + quotes + ";",
            "    private const string Verbatim = @\"",
            "public class SomeVerbatimTests { }\";",
            "    private const string Plain = \"public class SomeOrdinaryTests { } and \\\"AiCaution\\\"\";",
            "}",
            "");
        try
        {
            File.WriteAllText(path, source);
            var page = Page(@"src\AxKit.Core\AiCaution.cs");
            Assert.Contains("class AiCautionStandInTests", page);
            Assert.DoesNotContain(page, line => line.Contains("SomeRawTests", StringComparison.Ordinal)
                || line.Contains("SomeVerbatimTests", StringComparison.Ordinal)
                || line.Contains("SomeOrdinaryTests", StringComparison.Ordinal));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>
    /// The classes that run a changed script come first, apart from those that only read its name, so that a builder
    /// sees the script's own failures soonest (2026-12-27: a change to tools/trace.ps1 waited 45 minutes on classes
    /// that do not run it). CommitScriptTests writes a stand-in of pages.ps1 and runs none of the real one.
    /// </summary>
    [Fact]
    public void A_changed_script_gives_the_line_of_the_classes_that_run_it_before_the_line_of_the_others()
    {
        var page = Page(@"tools\pages.ps1");
        var runs = Array.IndexOf(page, "Runs it:");
        var reads = Array.IndexOf(page, "Reads every file:");
        Assert.True(runs >= 0 && reads > runs, string.Join("\n", page));
        // A part's lines are the commands under its title, one a test project.
        string AxKitLine(int title) => Assert.Single(
            page.Skip(title + 1).TakeWhile(line => line.StartsWith(@".\test.ps1 ", StringComparison.Ordinal)),
            line => line.StartsWith(@".\test.ps1 AxKit -Class ", StringComparison.Ordinal));
        var runner = AxKitLine(runs);
        Assert.Contains("PagesScriptTests", runner, StringComparison.Ordinal);
        Assert.DoesNotContain("CommitScriptTests", runner, StringComparison.Ordinal);
        var other = AxKitLine(reads);
        Assert.Contains("CommitScriptTests", other, StringComparison.Ordinal);
        Assert.DoesNotContain("PagesScriptTests", other, StringComparison.Ordinal);

        var document = Page(@"docs\axKit\components.json");
        Assert.Contains("Reads every file:", document);
        Assert.DoesNotContain("Runs it:", document);
    }

    /// <summary>
    /// With the old code gone (no Dispatch.cs, no components.json, security.json or data-map.json, no tests) the page is
    /// still made: what is not there is named in one line, the apps are those of AppTable, and a shared window type whose
    /// apps nobody lists reaches them all. With no project folder in src the check says that it looked at nothing.
    /// </summary>
    [Fact]
    public void Sources_that_are_not_there_are_named_in_one_line_and_a_check_of_nothing_fails()
    {
        const string Absent = @"Not there, so read as empty: docs\axKit\components.json, docs\axKit\security.json, docs\axKit\data-map.json, tests";
        using var folder = new TempFolder("touches-alone");
        var root = SourceTexts.RepositoryRoot();
        foreach (var script in new[] { "touches.ps1", "apps.ps1", "ordinal.ps1" })
        {
            folder.File("tools/" + script, File.ReadAllText(Path.Combine(root, "tools", script)));
        }

        folder.File("src/AxKit.Core/Contracts/AppTable.cs", File.ReadAllText(Path.Combine(root, "src", "AxKit.Core", "Contracts", "AppTable.cs")));
        folder.File("src/AxKit.Forms/ItemForm.cs", "// Security rule SR-1: a rule of a record that is gone.\nclass ItemForm { }\n");

        ProcessResult Touches(params string[] arguments)
        {
            var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = folder.Path };
            foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(folder.Path, "tools", "touches.ps1") }.Concat(arguments))
            {
                start.ArgumentList.Add(argument);
            }

            var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
            Assert.False(result.TimedOut, "touches.ps1 did not end");
            return result;
        }

        var page = Touches(@"src\AxKit.Forms\ItemForm.cs");
        Assert.True(page.ExitCode == 0, page.Printed + page.Error);
        Assert.StartsWith(Absent, page.Printed, StringComparison.Ordinal);
        Assert.Contains($"reaches {AxKit.Core.Contracts.AppTable.Rows.Count} app(s): axAI, ", page.Printed, StringComparison.Ordinal);
        Assert.Contains("SR-1: not in security.json", page.Printed, StringComparison.Ordinal);

        // An app of the list whose folders are not there: one line, by its name or its word.
        foreach (var word in new[] { "axRead", "read" })
        {
            var app = Touches(word);
            Assert.Equal(1, app.ExitCode);
            Assert.Equal([Absent, "axRead has no folder in src: nothing of it is there to touch."], app.Printed.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n'));
            Assert.Equal(string.Empty, app.Error.Trim());
        }

        var check = Touches("-Check");
        Assert.True(check.ExitCode == 0, check.Printed + check.Error);
        Assert.Contains(Absent, check.Printed, StringComparison.Ordinal);
        Assert.Contains("for 2 project folders", check.Printed, StringComparison.Ordinal);

        Directory.Delete(Path.Combine(folder.Path, "src"), recursive: true);
        var nothing = Touches("-Check");
        Assert.Equal(1, nothing.ExitCode);
        Assert.Contains("the list of the apps", nothing.Printed, StringComparison.Ordinal);
        Assert.Contains("src has no project folder: nothing was looked at.", nothing.Printed, StringComparison.Ordinal);
    }

    private static void Git(string repository, params string[] arguments)
    {
        var start = new ProcessStartInfo("git");
        foreach (var argument in new[] { "-C", repository }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"git {string.Join(' ', arguments)} did not end");
        Assert.True(result.ExitCode == 0, $"git {string.Join(' ', arguments)}: {result.Printed}{result.Error}");
    }

    /// <summary>
    /// A stand-in repository holding copies of the tools and of the files the page reads, whose origin/main gained a
    /// commit (a file of AxKit.Forms) after the branch was made; the branch changed a file of AxKit.Core. Returns the
    /// printed page of <c>touches.ps1 -Changed</c>.
    /// </summary>
    private static string ChangedPageOfBranchBehindOrigin(string folder)
    {
        var root = SourceTexts.RepositoryRoot();
        var repository = Path.Combine(folder, "repository");
        Directory.CreateDirectory(Path.Combine(repository, "tools"));
        Directory.CreateDirectory(Path.Combine(repository, "docs", "axKit"));
        Directory.CreateDirectory(Path.Combine(repository, "src", "AxKit.Core"));
        Directory.CreateDirectory(Path.Combine(repository, "src", "AxKit.Forms"));
        foreach (var script in Directory.GetFiles(Path.Combine(root, "tools"), "*.ps1"))
        {
            File.Copy(script, Path.Combine(repository, "tools", Path.GetFileName(script)));
        }

        foreach (var json in new[] { "components.json", "security.json", "data-map.json" })
        {
            File.Copy(Path.Combine(root, "docs", "axKit", json), Path.Combine(repository, "docs", "axKit", json));
        }

        File.Copy(Path.Combine(root, "src", "AxKit.Core", "Dispatch.cs"), Path.Combine(repository, "src", "AxKit.Core", "Dispatch.cs"));
        Git(repository, "init", "-q", "-b", "main");
        Git(repository, "config", "user.name", "test");
        Git(repository, "config", "user.email", "test");
        Git(repository, "config", "core.autocrlf", "false");
        File.WriteAllText(Path.Combine(repository, "src", "AxKit.Forms", "NewerOnly.cs"), "namespace AxKit.Forms;\n");
        Git(repository, "add", "-A");
        Git(repository, "commit", "-q", "-m", "The base");
        Git(repository, "checkout", "-q", "-b", "branch");
        File.WriteAllText(Path.Combine(repository, "src", "AxKit.Core", "BranchOnly.cs"), "namespace AxKit.Core;\n");
        Git(repository, "add", "-A");
        Git(repository, "commit", "-q", "-m", "The branch's change");
        Git(repository, "checkout", "-q", "main");
        File.WriteAllText(Path.Combine(repository, "src", "AxKit.Forms", "NewerOnly.cs"), "namespace AxKit.Forms;\n// pushed later\n");
        Git(repository, "add", "-A");
        Git(repository, "commit", "-q", "-m", "A later push");
        Git(repository, "update-ref", "refs/remotes/origin/main", "main");
        Git(repository, "checkout", "-q", "branch");

        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = repository };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository, "tools", "touches.ps1"), "-Changed" })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "touches.ps1 did not end");
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        return result.Printed;
    }

    /// <summary>
    /// <c>-Changed</c> counts a worktree's own changes alone (2026-12-28: worktrees made before three pushes were owed
    /// the test classes of those pushes' files): a file changed on the branch is named, and one that only origin/main
    /// gained after the branch was made is not.
    /// </summary>
    [Fact]
    public void Changed_names_the_files_of_the_branch_and_not_those_origin_main_gained_after_it_was_made()
    {
        using var temp = new TempFolder("touches-merge-base");

        var page = ChangedPageOfBranchBehindOrigin(temp.Path);

        Assert.Contains(@"src\AxKit.Core", page, StringComparison.Ordinal);
        Assert.DoesNotContain("AxKit.Forms", page, StringComparison.Ordinal);
    }

    [Fact]
    public void A_name_that_is_no_path_and_no_app_is_refused_and_a_file_the_commit_takes_out_is_not()
    {
        // The commit step names every file of the commit, the ones it takes out too: those are passed over (git's
        // tree of the last commit knows them), while a name nothing knows is still refused, a typing mistake.
        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = SourceTexts.RepositoryRoot() };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "touches.ps1"), @"src\AxPass\NoSuchFileOfThisName.cs" })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "touches.ps1 did not end");
        Assert.Equal(1, result.ExitCode);
        Assert.Contains("is neither a path that exists nor an app", result.Printed, StringComparison.Ordinal);

        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "touches.ps1"));
        Assert.Contains("ls-tree -r --name-only HEAD", script, StringComparison.Ordinal);
    }
}
