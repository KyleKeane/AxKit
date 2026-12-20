using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/scripts-with.ps1</c>, on two small window scripts of the test's own: the lines that hold a sentence or a key
/// press are printed with their script, line number and the goal or check they stand in.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "assistant")]
public sealed class ScriptsWithScriptTests
{
    private static TempFolder Repository()
    {
        var repository = TrackingScriptRun.Repository("scripts-with-script", "scripts-with.ps1");
        repository.File("tests/scripts/axOne/01-first.txt", "# Workflow: First\nstart one\n# Goal: Move down\nkeys down\nexpect said Edge\n# Check: Leave\nkeys Ctrl+End escape\nexpect said Gone\n");
        repository.File("tests/scripts/axTwo/01-other.txt", "# Goal: Another\nkeys down\nexpect said edge of the list\n");
        return repository;
    }

    private static string[] Lines(string printed) => printed.ReplaceLineEndings("\n").TrimEnd().Split('\n');

    [Fact]
    public void Words_find_the_lines_with_their_script_line_and_goal_and_an_app_narrows_them()
    {
        using var repository = Repository();

        var all = TrackingScriptRun.Run(repository, "scripts-with.ps1", "said", "edge");
        Assert.Equal(0, all.ExitCode);
        Assert.Equal(
            ["axOne/01-first.txt:5: expect said Edge  [in Goal: Move down]", "axTwo/01-other.txt:3: expect said edge of the list  [in Goal: Another]", "scripts-with: 2 lines in 2 scripts."],
            Lines(all.Printed));

        var one = TrackingScriptRun.Run(repository, "scripts-with.ps1", "Gone", "-App", "axone");
        Assert.Equal(["axOne/01-first.txt:8: expect said Gone  [in Check: Leave]", "scripts-with: 1 lines in 1 scripts."], Lines(one.Printed));

        var none = TrackingScriptRun.Run(repository, "scripts-with.ps1", "nowhere");
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("scripts-with: no line of the window scripts holds that.", none.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_key_finds_the_keys_lines_that_press_it_whole_without_regard_to_case_and_one_of_two_on_a_line()
    {
        using var repository = Repository();

        var end = TrackingScriptRun.Run(repository, "scripts-with.ps1", "-Key", "ctrl+end");
        Assert.Equal(["axOne/01-first.txt:7: keys Ctrl+End escape  [in Check: Leave]", "scripts-with: 1 lines in 1 scripts."], Lines(end.Printed));

        var down = TrackingScriptRun.Run(repository, "scripts-with.ps1", "-Key", "down", "-App", "axTwo");
        Assert.Equal(["axTwo/01-other.txt:2: keys down  [in Goal: Another]", "scripts-with: 1 lines in 1 scripts."], Lines(down.Printed));

        var neither = TrackingScriptRun.Run(repository, "scripts-with.ps1");
        Assert.Equal(1, neither.ExitCode);
        Assert.Contains("scripts-with: give the words to look for, or -Key <key>.", neither.Printed, StringComparison.Ordinal);
    }
}
