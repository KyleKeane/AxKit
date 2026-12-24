using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// The inventory of how each step travels with NVDA listening (<see cref="ScriptLines.WithNvda"/>; the maintainer's
/// ask of 2026-12-16): every operation the engine knows has its entry, each of the closed lists, and the table of
/// docs/axKit/automation.md section 3 says the same. And the step <c>quick</c>, which presses real keys at a person's
/// pace, read, worded and refused as the other steps are.
/// </summary>
[Trait("Holds", "workflows")]
public sealed class NvdaPathTests
{
    [Fact]
    public void Every_operation_says_how_it_travels_with_NVDA()
    {
        Assert.Equal(ScriptLines.Known.Order(StringComparer.Ordinal), ScriptLines.WithNvda.Keys.Order(StringComparer.Ordinal));
        foreach (var (operation, path) in ScriptLines.WithNvda)
        {
            Assert.True(NvdaPath.Sends.Contains(path.Send), operation);
            Assert.True(NvdaPath.Reads.Contains(path.Read), operation);
        }
    }

    [Fact]
    public void The_table_of_automation_md_says_what_the_inventory_holds()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "AxKit.sln")))
        {
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("No repository above the tests.");
        }

        var page = File.ReadAllText(Path.Combine(root, "docs", "axKit", "automation.md"));
        var missing = ScriptLines.WithNvda
            .Where(entry => !page.Contains($"| `{entry.Key}` | {entry.Value.Send} | {entry.Value.Read} |", StringComparison.Ordinal))
            .Select(entry => entry.Key)
            .ToList();
        Assert.True(missing.Count == 0, "Rows of automation.md section 3's table that differ from ScriptLines.WithNvda: " + string.Join(", ", missing));
    }

    [Fact]
    public void A_quick_step_is_read_with_its_pace_and_its_keys()
    {
        var step = ScriptReader.Step("quick 120 down down up", 7);
        Assert.Equal("quick", step.Do);
        Assert.Equal("120", step.Value("ms"));
        Assert.Equal("down down up", step.Value("keys"));
        Assert.Equal("Press quickly, one every 120 milliseconds, Down, Down, Up", StepText.Sentence(step));
        Assert.Equal("quick 120 down down up", ScriptLines.Line(step));
        Assert.True(ScriptReader.IsInput("quick 30 down down"));
        Assert.Contains("quick", ScriptLines.Known);
        Assert.Null(ScriptLines.BadNumber("quick 30 down down"));
    }

    [Fact]
    public void A_hold_step_is_read_with_its_moment_and_its_length_and_is_no_input()
    {
        var step = ScriptReader.Step("hold 45 300", 7);
        Assert.Equal("hold", step.Do);
        Assert.Equal("45", step.Value("after"));
        Assert.Equal("300", step.Value("ms"));
        Assert.Equal("hold 45 300", ScriptLines.Line(step));
        Assert.Contains("300", StepText.Sentence(step), StringComparison.Ordinal);
        Assert.Contains("45", StepText.Sentence(step), StringComparison.Ordinal);
        // A person does not do it: no input step, so never a numbered sentence of a workflow page.
        Assert.False(ScriptReader.IsInput("hold 0 300"));
        Assert.Contains("hold", ScriptLines.Known);
        Assert.Equal(NvdaPath.ThreadHeld, ScriptLines.WithNvda["hold"].Send);
        Assert.Null(ScriptLines.BadNumber("hold 0 300"));
        Assert.Null(ScriptLines.BadNumber($"hold 20 {ScriptLines.MaxHoldMs}"));
    }

    /// <summary>
    /// The step away (bundle SPEC AX-7.15): the window left and come back to, read with no value, an input step (a
    /// person goes to another window and back), worded for the rows, free in a goal's count as a window taken is, and
    /// played by a workflow as by a script.
    /// </summary>
    [Fact]
    public void An_away_step_is_read_with_no_value_and_is_an_input_step()
    {
        var step = ScriptReader.Step("away", 7);
        Assert.Equal("away", step.Do);
        Assert.Empty(step.Values);
        Assert.Equal("away", ScriptLines.Line(step));
        Assert.Equal("Go to another window and come back to this one", StepText.Sentence(step));
        Assert.True(ScriptReader.IsInput("away"));
        Assert.True(ScriptReader.IsInput("iffound away"));
        Assert.False(ScriptReader.IsInput("awayx"));
        Assert.Contains("away", ScriptLines.Known);
        Assert.Empty(ScriptLines.Takes["away"]);
        Assert.Equal(NvdaPath.WindowLeft, ScriptLines.WithNvda["away"].Send);
        Assert.Null(ScriptLines.BadNumber("away"));
        var workflow = ScriptReader.Parse(["# Workflow: W", "start down", "# Check: C", "keys down", "away", "expect focus x"], "w", @"C:\w.txt");
        Assert.Null(ScriptLines.CannotRun(workflow, nvda: false));
        var goal = Assert.Single(GoalCounts.Of("tests/scripts/axDown/90-x.txt", ["# Workflow: W", "start down", "# Goal: G", "keys down", "away", "expect focus x"], []));
        Assert.Equal(1, goal.Actions);
    }

    [Theory]
    [InlineData("hold")]
    [InlineData("hold 300")]
    [InlineData("hold soon 300")]
    [InlineData("hold 0 long")]
    [InlineData("hold -5 300")]
    [InlineData("hold 0 0")]
    [InlineData("hold 0 2001")]
    [InlineData("hold 2001 300")]
    [InlineData("hold 0 300 400")]
    public void A_hold_without_its_two_numbers_or_longer_than_the_bound_is_refused_before_a_run(string line)
    {
        Assert.Contains($"\"{line}\"", ScriptLines.BadNumber(line), StringComparison.Ordinal);
        var workflow = ScriptReader.Parse(["start down", line], "w", @"C:\w.txt");
        Assert.NotNull(ScriptLines.CannotRun(workflow, nvda: false));
    }

    [Theory]
    [InlineData("quick")]
    [InlineData("quick down down")]
    [InlineData("quick 120")]
    [InlineData("quick 0 down")]
    [InlineData("quick -5 down")]
    [InlineData("quick fast down")]
    public void A_quick_step_without_a_pace_or_keys_is_refused_before_a_run(string line)
    {
        // The refusal names the line, before anything of the run starts.
        Assert.Contains($"\"{line}\"", ScriptLines.BadNumber(line), StringComparison.Ordinal);
        var workflow = ScriptReader.Parse(["start down", line], "w", @"C:\w.txt");
        Assert.NotNull(ScriptLines.CannotRun(workflow, nvda: false));
    }
}
