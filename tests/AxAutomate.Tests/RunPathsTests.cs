using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// A refusal never fails on a word that stands only in the run's own folder (<see cref="RunPaths"/>; docs/axKit/automation.md
/// section 3, "A refusal and the run's own folder"): the pass of 2026-12-21 failed <c>refuse mcp reports</c> on the
/// folder "axTask-your-reports-window-42" in a window's title, and <c>refuse spoken Home</c> on its "\home\AxKit\reports".
/// </summary>
public sealed class RunPathsTests
{
    /// <summary>A run's folder as the command line makes it, named after its script.</summary>
    private const string Folder = @"C:\Temp\axkit-automate\4242-231500\axTask-your-reports-window-42";

    [Fact]
    public void A_refused_word_that_stands_only_in_the_runs_path_does_not_fail()
    {
        // The window's title as the channel and axKit Tools give it: JSON, the back slashes doubled.
        var answer = """{"windows":[{"app":"axTask","title":"Lists, axTask, C:\\Temp\\axkit-automate\\4242-231500\\axTask-your-reports-window-42\\tasks (axKit Tools: read)"}]}""";
        Assert.False(Run.Matches(answer, "reports", Folder));

        // As NVDA says a title: the back slashes single, the run's home folder after the run's folder, case ignored.
        var said = @"Lists, axTask, c:\temp\AXKIT-AUTOMATE\4242-231500\axTask-your-reports-window-42\home\AxKit\reports (axKit Tools: none) window";
        Assert.False(Speech.Holds(RunPaths.Judged(said, "Home", Folder), "Home"));
        Assert.False(Speech.Holds(RunPaths.Judged(said, "reports", Folder), "reports"));

        // With forward slashes.
        Assert.False(RunPaths.Judged("Opened C:/Temp/axkit-automate/4242-231500/axTask-your-reports-window-42/home/AxKit/reports", "reports", Folder).Contains("reports", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void The_same_word_said_outside_the_path_fails()
    {
        var answer = """{"windows":[{"app":"axTask","title":"Your reports, axTask, C:\\Temp\\axkit-automate\\4242-231500\\axTask-your-reports-window-42\\home\\AxKit\\reports (axKit Tools: none)"}]}""";
        Assert.True(Run.Matches(answer, "reports", Folder));
        Assert.True(Run.Matches(answer, "Your reports", Folder));

        // The path ends at a white space, a comma or a quote: what follows it is judged.
        var said = @"C:\Temp\axkit-automate\4242-231500\axTask-your-reports-window-42\tasks, Home list";
        Assert.True(Speech.Holds(RunPaths.Judged(said, "Home", Folder), "Home"));
        Assert.Equal(", Home list", RunPaths.Without(said, Folder));
        Assert.Equal("Saved  and closed", RunPaths.Without(@"Saved C:\Temp\axkit-automate\4242-231500\axTask-your-reports-window-42\notes.md and closed", Folder));
    }

    [Fact]
    public void A_path_of_another_folder_is_not_cut()
    {
        // Another run's folder, and a folder whose name only starts like the run's.
        Assert.True(Run.Matches(@"C:\Temp\axkit-automate\4242-231500\axTask-other-reports-7\home", "reports", Folder));
        Assert.True(Run.Matches(@"C:\Temp\axkit-automate\4242-231500\axTask-your-reports-window-420\home", "reports", Folder));
        Assert.Equal(@"D:\reports\home", RunPaths.Without(@"D:\reports\home", Folder));

        // No folder, nothing cut.
        Assert.Equal(@"C:\Temp\x\reports", RunPaths.Without(@"C:\Temp\x\reports", string.Empty));
    }

    [Fact]
    public void A_refused_path_sees_the_text_whole()
    {
        // A refusal of a path in the run's folder is written with its separator: the reports' window listed fails.
        var answer = """{"windows":[{"title":"Your reports, axTask, C:\\Temp\\axkit-automate\\4242-231500\\axTask-your-reports-window-42\\home\\AxKit\\reports"}]}""";
        Assert.True(Run.Matches(answer, @"AxKit\\reports", Folder));
        Assert.True(Run.Matches(answer, @"AxKit\reports", Folder));
        Assert.True(RunPaths.NamesAPath(@"\p"));
        Assert.True(RunPaths.NamesAPath("a/b"));
        Assert.False(RunPaths.NamesAPath("reports"));
        Assert.Equal(@"x C:\Temp\axkit-automate\4242-231500\axTask-your-reports-window-42\p", RunPaths.Judged(@"x C:\Temp\axkit-automate\4242-231500\axTask-your-reports-window-42\p", @"\p", Folder));
    }

    [Fact]
    public void An_expectation_matches_the_path_as_before()
    {
        var answer = """{"title":"C:\\Temp\\axkit-automate\\4242-231500\\axTask-your-reports-window-42\\tasks"}""";
        Assert.True(Run.Matches(answer, "reports"));
        Assert.True(Run.Matches(answer, "reports", null));
    }
}
