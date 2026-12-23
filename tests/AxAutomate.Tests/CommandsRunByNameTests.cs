using AxAutomate.Core;
using AxKit.Core;

namespace AxAutomate.Tests;

/// <summary>
/// Every command of the catalogue runs by its name (docs/axKit/plan.md, phase 2, lock 1; docs/axKit/user-workflows.md
/// WF-1): each row of <c>docs/axKit/window-commands.json</c> that is not of keys alone is found, in its own app, by the
/// one resolver a tool's run uses (<see cref="CommandNames.Resolve"/>, as <c>McpRun.Find</c> calls it): by its label
/// when no other row of the app has it, else by its label with its menu path, and in either case as exactly itself.
/// A row that is found by neither is in <see cref="Unresolved"/>, with why; the list can only shrink.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class CommandsRunByNameTests
{
    /// <summary>The rows no name finds, as "app | label | menu", each with its reason; a row that now resolves must leave the list.</summary>
    private static readonly Dictionary<string, string> Unresolved = new(StringComparer.Ordinal)
    {
    };

    private sealed record Counts(int Rows, int ByLabel, int ByMenuPath, List<string> Failed);

    private static Counts Measure()
    {
        var apps = CommandInventory.Read(File.ReadAllText(Path.Combine(Root(), "docs", "axKit", "window-commands.json")));
        int rows = 0, byLabel = 0, byMenu = 0;
        var failed = new List<string>();
        foreach (var app in apps)
        {
            var named = app.Commands.Where(row => !row.KeyOnly).ToList();
            var names = named.Select(row => new CommandName(row.Label, row.Menu)).ToList();
            for (var i = 0; i < named.Count; i++)
            {
                rows++;
                var alone = CommandNames.Resolve(names, named[i].Label);
                if (alone.Match == CommandMatch.Found && alone.Index == i)
                {
                    byLabel++;
                    continue;
                }

                var with = CommandNames.Resolve(names, named[i].Label, named[i].Menu);
                if (with.Match == CommandMatch.Found && with.Index == i)
                {
                    byMenu++;
                    continue;
                }

                failed.Add($"{app.App} | {named[i].Label} | {named[i].Menu}");
            }
        }

        return new Counts(rows, byLabel, byMenu, failed);
    }

    [Fact]
    public void Every_command_of_the_catalogue_runs_by_its_name_or_is_a_listed_exception()
    {
        var counts = Measure();
        var unlisted = counts.Failed.Where(row => !Unresolved.ContainsKey(row)).ToList();
        Assert.True(unlisted.Count == 0,
            $"{counts.Rows} rows, {counts.ByLabel} by label alone, {counts.ByMenuPath} only with the menu path, {counts.Failed.Count} not at all; unlisted: {string.Join("; ", unlisted)}");
    }

    [Fact]
    public void The_list_of_rows_no_name_finds_keeps_only_rows_that_still_fail()
    {
        var failed = Measure().Failed;
        var gone = Unresolved.Keys.Where(row => !failed.Contains(row)).ToList();
        Assert.True(gone.Count == 0, $"These rows resolve now and leave the list: {string.Join("; ", gone)}");
    }

    private static string Root()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "AxKit.sln")))
        {
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("No repository above the tests.");
        }

        return root;
    }
}
