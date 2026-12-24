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
    private static string[] Page(string target)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell) { WorkingDirectory = SourceTexts.RepositoryRoot() };
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "touches.ps1"), target })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "touches.ps1 did not end");
        Assert.True(result.ExitCode == 0, result.Printed + result.Error);
        return [.. result.Printed.Split('\n').Select(line => line.Trim())];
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
        var own = Directory.GetFiles(folder, "axTask-*.txt").Select(Path.GetFileName).ToArray();
        Assert.NotEmpty(own);
        var page = Page("axTask");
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
    /// named with that class (2026-12-23: PictureText.cs and HandKeyTests of AxKit.Tests, unrun by axPreview's tests).
    /// </summary>
    [Fact]
    public void A_file_a_slow_class_or_another_projects_ratchet_holds_is_named_with_the_line_that_runs_it()
    {
        var tool = Page(@"tools\pages.ps1");
        Assert.Contains("class PagesScriptTests (AxKit.Tests)", tool);
        Assert.Contains(tool, line => line.StartsWith(@".\test.ps1 AxKit -Class ", StringComparison.Ordinal) && line.Contains("PagesScriptTests", StringComparison.Ordinal));

        var picture = Page(@"src\AxPreview.Core\PictureText.cs");
        Assert.Contains("class HandKeyTests (AxKit.Tests)", picture);
        Assert.Contains(picture, line => line.StartsWith(@".\test.ps1 AxKit -Class ", StringComparison.Ordinal) && line.Contains("HandKeyTests", StringComparison.Ordinal));
        // A class named only inside a test's string (a planted source) is no class to run.
        Assert.DoesNotContain(picture, line => line.Contains("class KnownTests", StringComparison.Ordinal));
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
