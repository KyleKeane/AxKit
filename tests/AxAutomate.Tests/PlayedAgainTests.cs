using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// A script that failed in a run of several, played once more alone (PlayedAgain, docs/axKit/automation.md "A failed
/// script played again alone"): when it plays, and the fixed form of the lines the run then says.
/// </summary>
public sealed class PlayedAgainTests
{
    private static ScriptResult FailedAt(int number, string text) =>
        new(false, string.Empty, new LineResult(new ScriptLine(number, text, null), false, "waited 60 s"), [], false);

    [Fact]
    public void Only_a_run_of_several_scripts_on_the_hidden_desktop_with_a_failure_plays_again()
    {
        Assert.True(PlayedAgain.Plays(scripts: 9, failed: 2, nvda: false, stopped: false, off: false));
        Assert.False(PlayedAgain.Plays(scripts: 9, failed: 0, nvda: false, stopped: false, off: false));
        // A run of one script: nothing to tell apart.
        Assert.False(PlayedAgain.Plays(scripts: 1, failed: 1, nvda: false, stopped: false, off: false));
        // The pass with NVDA is never played twice.
        Assert.False(PlayedAgain.Plays(scripts: 9, failed: 2, nvda: true, stopped: false, off: false));
        Assert.False(PlayedAgain.Plays(scripts: 9, failed: 2, nvda: false, stopped: true, off: false));
        // --no-replay.
        Assert.False(PlayedAgain.Plays(scripts: 9, failed: 2, nvda: false, stopped: false, off: true));
    }

    [Fact]
    public void A_script_that_failed_again_at_the_same_step_is_a_fault_of_the_script_or_the_program()
    {
        var first = PlayedAgain.Where(FailedAt(121, "expect said Saved"));
        var second = PlayedAgain.Where(FailedAt(121, "expect said Saved"));
        Assert.Equal("line 121, expect said Saved", first);
        Assert.Equal(
            "Again alone, failed again: 06-entries.txt at line 121, expect said Saved: a fault of the script or the program, to find before the push.",
            PlayedAgain.FailedAgain("06-entries.txt", first, second));
    }

    [Fact]
    public void A_script_that_failed_again_at_another_step_names_both()
    {
        Assert.Equal(
            "Again alone, failed again: 03-x.txt at line 80, keys enter (in the run at line 73, expect focus Name): a fault of the script or the program, to find before the push.",
            PlayedAgain.FailedAgain("03-x.txt", PlayedAgain.Where(FailedAt(73, "expect focus Name")), PlayedAgain.Where(FailedAt(80, "keys enter"))));
    }

    [Fact]
    public void A_script_that_passed_alone_is_the_runs_or_the_computers_load_and_is_played_again_by_its_file()
    {
        Assert.Equal(
            "Again alone, passed: 33-x.txt: failed under the run or the computer's load; play it again by its file, tests\\scripts\\axTask\\33-x.txt.",
            PlayedAgain.PassedAlone("33-x.txt", "tests\\scripts\\axTask\\33-x.txt"));
    }

    [Fact]
    public void The_last_line_gives_the_two_counts_and_every_line_starts_with_the_prefix()
    {
        Assert.Equal("Again alone: 1 failed again, 3 passed alone.", PlayedAgain.Counts(1, 3));
        Assert.Equal("Again alone: the 4 failed script(s), each played once more with nothing else of the run going.", PlayedAgain.Starting(4));
        Assert.StartsWith(PlayedAgain.Prefix, PlayedAgain.Counts(0, 1), StringComparison.Ordinal);
        Assert.StartsWith(PlayedAgain.Prefix, PlayedAgain.PassedAlone("a.txt", "a.txt"), StringComparison.Ordinal);
        Assert.StartsWith(PlayedAgain.Prefix, PlayedAgain.FailedAgain("a.txt", "x", "x"), StringComparison.Ordinal);
    }

    [Fact]
    public void Where_names_a_failure_after_the_steps_and_one_outside_them_and_cuts_a_long_step()
    {
        var after = new ScriptResult(false, string.Empty, null, ["a log of the run holds an ERROR line"], false);
        Assert.Equal("after the steps, a log of the run holds an ERROR line", PlayedAgain.Where(after));
        Assert.Equal("outside its steps", PlayedAgain.Where(new ScriptResult(false, string.Empty, null, [], false)));
        var cut = PlayedAgain.Where(FailedAt(5, "type " + new string('a', 400)));
        Assert.Equal("line 5, ".Length + PlayedAgain.Longest + " ...".Length, cut.Length);
        Assert.EndsWith(" ...", cut, StringComparison.Ordinal);
    }

    [Fact]
    public void A_file_under_the_repository_is_named_from_its_top_and_one_outside_it_whole()
    {
        var repository = Path.Combine(Path.GetTempPath(), "axkit-playedagain-repo");
        Assert.Equal(Path.Combine("tests", "scripts", "axTask", "33-x.txt"), PlayedAgain.FileOf(Path.Combine(repository, "tests", "scripts", "axTask", "33-x.txt"), repository));
        var outside = Path.Combine(Path.GetTempPath(), "axkit-work", "copy.txt");
        Assert.Equal(outside, PlayedAgain.FileOf(outside, repository));
        Assert.Equal(outside, PlayedAgain.FileOf(outside, null));
    }
}
