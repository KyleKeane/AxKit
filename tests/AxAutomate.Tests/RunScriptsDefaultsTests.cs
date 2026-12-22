namespace AxAutomate.Tests;

/// <summary>
/// tools/run-scripts.ps1 checks the command inventory by default: were the default off, a run after a menu change would
/// leave the inventory unchecked and a separate rewrite would have to be remembered. The check only reads the
/// inventory, prints each row that changed, gives the command that writes them and ends with exit code 3. Read from the
/// script, as the other tools' rules are.
/// </summary>
[Trait("Holds", "workflows")]
public sealed class RunScriptsDefaultsTests
{
    private static string Script() => File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "run-scripts.ps1"));

    [Fact]
    public void The_inventory_is_checked_by_default()
    {
        Assert.Contains("[ValidateSet('check', 'write', 'rewrite', 'off')][string]$Inventory = 'check',", Script(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_stale_inventory_names_its_rows_and_the_command_that_writes_them()
    {
        var script = Script();
        // The rows follow the runner's line, indented, and are printed with it.
        Assert.Contains("if ($line -match '^The command inventory (is stale|dropped)') { $rows = $true }", script, StringComparison.Ordinal);
        Assert.Contains("Write them with: .\\tools\\run-scripts.ps1 $again -Inventory write; then .\\tools\\workflows.ps1", script, StringComparison.Ordinal);
        Assert.Contains("if ($stale) { exit 3 }", script, StringComparison.Ordinal);
    }

    [Fact]
    public void The_rows_a_write_dropped_are_printed_under_their_heading_and_end_with_exit_code_4_not_as_a_failure()
    {
        // docs/axKit/user-workflows.md WF-2.9b: the runner's heading starts "The command inventory dropped", its rows
        // follow indented; a run whose scripts passed ends with 4, and 4 is no failed script.
        var script = Script();
        Assert.StartsWith("The command inventory dropped", InventoryRunDroppedHeading(), StringComparison.Ordinal);
        Assert.Contains("if ($code -eq 4) { $dropped = $true }", script, StringComparison.Ordinal);
        Assert.Contains("if ($code -ne 0 -and $code -ne 3 -and $code -ne 4) { $failed = $true }", script, StringComparison.Ordinal);
        Assert.Contains("if ($dropped) { exit 4 }", script, StringComparison.Ordinal);
    }

    [Fact]
    public void A_failed_script_is_played_again_alone_by_default_and_its_lines_are_printed_and_never_with_nvda()
    {
        // docs/axKit/automation.md, "A failed script played again alone": on unless -NoReplay, which hands the runner
        // its option; the lines pass the filter of a run without -Full; the runner's loop asks PlayedAgain with the
        // NVDA tier, and the second playing feeds nothing of the verdict.
        var script = Script();
        Assert.Contains("[switch]$NoReplay", script, StringComparison.Ordinal);
        Assert.Contains($"if ($NoReplay) {{ $arguments += '{AxAutomate.Core.PlayedAgain.Option}' }}", script, StringComparison.Ordinal);
        Assert.Contains($"|{AxAutomate.Core.PlayedAgain.Prefix}|", script, StringComparison.Ordinal);
        var runner = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "AxAutomate", "Program.cs"));
        Assert.Contains("PlayedAgain.Plays(scripts.Count, failedResults.Count, Run.Nvda, Run.Stopped is not null, options.NoReplay)", runner, StringComparison.Ordinal);
        var again = runner[runner.IndexOf("PlayedAgain.Plays(", StringComparison.Ordinal)..runner.IndexOf("PlayedAgain.Counts(", StringComparison.Ordinal)];
        Assert.DoesNotContain("failed.Add", again, StringComparison.Ordinal);
        Assert.DoesNotContain("RecordRun.", again, StringComparison.Ordinal);
        Assert.DoesNotContain("InventoryRun.", again, StringComparison.Ordinal);
        Assert.DoesNotContain("GraphRun.", again, StringComparison.Ordinal);
        Assert.DoesNotContain("goalResults", again, StringComparison.Ordinal);
    }

    /// <summary>The runner's heading of the dropped rows, read from its source (the runner is a program, not referenced by the tests).</summary>
    private static string InventoryRunDroppedHeading()
    {
        var source = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "AxAutomate", "InventoryRun.cs"));
        const string start = "public const string Dropped = \"";
        var at = source.IndexOf(start, StringComparison.Ordinal);
        Assert.True(at >= 0, "InventoryRun.Dropped is not in tools/AxAutomate/InventoryRun.cs");
        return source[(at + start.Length)..];
    }
}
