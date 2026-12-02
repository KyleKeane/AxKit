using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// A folder run plays every script it does not name as passed over, and names why for each one passed over
/// (<see cref="FolderChoice"/>; the item "AxAutomate: a folder run of tests/scripts/axJSON plays only four of its eight
/// scripts", 2026-12-01: under --inventory write the four scripts with no do step were passed over and only counted).
/// </summary>
public sealed class FolderChoiceTests
{
    [Fact]
    public void A_folder_run_of_axJSON_plays_all_eight_scripts()
    {
        var folder = Path.Combine(SourceTexts.RepositoryRoot(), "tests", "scripts", "axJSON");
        var scripts = FolderChoice.Scripts(folder);
        Assert.Equal(8, scripts.Count);
        var (playing, passed) = FolderChoice.Choose(scripts, live: false, aiTools: false);
        Assert.Equal(scripts, playing);
        Assert.Empty(passed);
    }

    /// <summary>Over every folder of tests/scripts, in each mode: each script plays or is named with a reason, once, in the folder's order.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Every_script_plays_or_is_named_with_its_reason(bool live, bool aiTools)
    {
        var root = Path.Combine(SourceTexts.RepositoryRoot(), "tests", "scripts");
        foreach (var folder in Directory.GetDirectories(root))
        {
            var scripts = FolderChoice.Scripts(folder);
            var (playing, passed) = FolderChoice.Choose(scripts, live, aiTools);
            Assert.Equal(scripts, scripts.Where(script => playing.Contains(script) || passed.Any(over => over.Script == script)));
            Assert.Equal(scripts.Count, playing.Count + passed.Count);
            Assert.All(passed, over => Assert.True(over.Why is FolderChoice.LiveWhy or FolderChoice.AiToolsWhy));
            if (live)
            {
                Assert.DoesNotContain(passed, over => over.Why == FolderChoice.LiveWhy);
            }
        }
    }

    [Fact]
    public void A_live_script_is_named_and_passed_over_without_live()
    {
        using var temp = new TempFolder("axautomate-choice");
        var live = temp.File("01-live.txt", "# Workflow: Live\n# Needs: Claude Code signed in.\nstart claude {temp}\n");
        var plain = temp.File("02-plain.txt", "# Workflow: Plain\nstart down {temp}\\a.md\n");
        var (playing, passed) = FolderChoice.Choose(FolderChoice.Scripts(temp.Path), live: false, aiTools: false);
        Assert.Equal([plain], playing);
        Assert.Equal([new PassedOver(live, FolderChoice.LiveWhy)], passed);
        Assert.Equal($"Passed over: 01-live.txt, {FolderChoice.LiveWhy}.", FolderChoice.Line("01-live.txt", passed[0]));
        Assert.Equal(2, FolderChoice.Choose(FolderChoice.Scripts(temp.Path), live: true, aiTools: false).Playing.Count);
    }
}
