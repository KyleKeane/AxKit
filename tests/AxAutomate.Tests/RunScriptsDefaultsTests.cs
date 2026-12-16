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
        Assert.Contains("if ($line -match '^The command inventory is stale') { $rows = $true }", script, StringComparison.Ordinal);
        Assert.Contains("Write them with: .\\tools\\run-scripts.ps1 $again -Inventory write; then .\\tools\\workflows.ps1", script, StringComparison.Ordinal);
        Assert.Contains("if ($stale) { exit 3 }", script, StringComparison.Ordinal);
    }
}
