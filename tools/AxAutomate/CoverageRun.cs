using AxAutomate.Core;

namespace AxAutomate;

/// <summary>
/// The page of what the scripts reach of the command inventory printed, or whether it can be made (docs/axKit/local-help.md
/// LH-3.2, LH-3.3): <c>AxAutomate --coverage [--app &lt;app&gt;] [--unreached] [--check] [--repository &lt;folder&gt;]</c>,
/// which <c>tools/coverage.ps1</c> runs. It plays nothing, takes no lock and writes nothing. It reads every script of
/// <c>tests/scripts</c> and the command inventory, walks them (<see cref="Coverage.Walk"/>) and prints
/// <see cref="Coverage.Page"/>. With <c>--check</c> no page: each line of <see cref="Coverage.Problems"/>, or one line
/// that the page can be made. The exit code is 0 when the page was printed or can be made, 1 when it cannot (an
/// inventory that is no inventory, and under <c>--check</c> a problem), 2 for an app the inventory does not have.
/// </summary>
internal static class CoverageRun
{
    public static int Run(string repository, string? app, bool unreached, bool check, Action<string> say)
    {
        var inventoryPath = Full(repository, InventoryRun.File);
        if (!File.Exists(inventoryPath))
        {
            say($"{InventoryRun.File} is missing: the page counts its commands.");
            return 1;
        }

        var inventory = CommandInventory.Read(File.ReadAllText(inventoryPath));
        if (inventory.Count == 0)
        {
            say($"{InventoryRun.File} is not a command inventory of the format \"{CommandInventory.Format}\", or holds no app: put it right, then run tools\\coverage.ps1 again.");
            return 1;
        }

        string? only = null;
        if (app is not null)
        {
            only = Coverage.AppNamed(inventory, app);
            if (only is null)
            {
                say($"The inventory has no app {app}. Its apps: {string.Join(", ", inventory.Select(known => known.App))}.");
                return 2;
            }
        }

        var folder = Full(repository, GoalCounts.ScriptsFolder);
        var scripts = Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*.txt", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(repository, file).Replace('\\', '/'))
                .Order(StringComparer.Ordinal)
                .Select(path => new ReferenceScript(path, File.ReadAllLines(Full(repository, path))))
                .ToList()
            : [];
        var walked = Coverage.Walk(scripts, inventory);
        if (!check)
        {
            say(Coverage.Page(walked, inventory, only, unreached).TrimEnd('\n'));
            return 0;
        }

        var problems = Coverage.Problems(walked, inventory);
        foreach (var problem in problems)
        {
            say(problem);
        }

        if (problems.Count > 0)
        {
            say("The page cannot count these: a do step names a command by a name its window's app has once (docs/axKit/user-workflows.md WF-2.11), a menu step a text one of its rows answers, and every app of the inventory has its scripts.");
            return 1;
        }

        say($"The page can be made: {walked.Count} scripts, {inventory.Count} apps of the inventory.");
        return 0;
    }

    private static string Full(string repository, string path) =>
        Path.Combine(repository, path.Replace('/', Path.DirectorySeparatorChar));
}
