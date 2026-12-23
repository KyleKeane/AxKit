using System.Text;
using System.Text.Json;
using AxAutomate.Core;

namespace AxAutomate;

/// <summary>
/// The taxonomy held and its page written or checked: <c>AxAutomate --taxonomy [--check | --confirm] [--repository
/// &lt;folder&gt;]</c>, which <c>tools/taxonomy.ps1</c> runs. It plays nothing and takes no lock. It reads
/// <c>docs/axKit/taxonomy.json</c>, every script of <c>tests/scripts</c>, the command inventory and the tasks of
/// <c>docs/axKit/computer-tasks.json</c>, walks the scripts (<see cref="Coverage.Walk"/>), names every line of
/// <see cref="Taxonomy.Problems"/>, <see cref="Taxonomy.ReachDisagreements"/> and <see cref="Taxonomy.BaselineProblems"/>
/// (only <c>--confirm</c> first takes new ids into <see cref="Taxonomy.BaselinePath"/> and confirms the counts of the
/// workflows placed whole, and writes it; a plain write and a check hold the baseline as it is), and writes
/// <see cref="Taxonomy.PagePath"/> (<see cref="Taxonomy.Page"/>) with CRLF, UTF-8 without a byte order mark. With
/// <c>--check</c> nothing is written: the page on disk is compared with what a write would give, line ends aside. The
/// exit code is 0 when the file holds and the page was written or is current, 1 otherwise.
/// </summary>
internal static class TaxonomyRun
{
    /// <summary>The tasks' file from the repository's root.</summary>
    public const string TasksFile = "docs/axKit/computer-tasks.json";

    public static int Run(string repository, bool check, bool confirm, Action<string> say)
    {
        var file = ReadFile(repository, Taxonomy.FilePath);
        var taxonomy = file is null ? null : Taxonomy.Read(file);
        if (taxonomy is null)
        {
            say($"{Taxonomy.FilePath} is missing or not a taxonomy of the format \"{Taxonomy.Format}\": put it right, or take it back from git.");
            return 1;
        }

        var inventoryText = ReadFile(repository, InventoryRun.File);
        var inventory = inventoryText is null ? [] : CommandInventory.Read(inventoryText);
        if (inventory.Count == 0)
        {
            say($"{InventoryRun.File} is missing or holds no app: the ways are read from it.");
            return 1;
        }

        var tasks = ReadTasks(ReadFile(repository, TasksFile));
        if (tasks is null)
        {
            say($"{TasksFile} is missing or has no list of tasks: the taxonomy places each of them.");
            return 1;
        }

        var folder = Full(repository, GoalCounts.ScriptsFolder);
        var scripts = Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*.txt", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(repository, path).Replace('\\', '/'))
                .Order(StringComparer.Ordinal)
                .Select(path => new ReferenceScript(path, File.ReadAllLines(Full(repository, path))))
                .ToList()
            : [];
        var walked = Coverage.Walk(scripts, inventory);
        var baselineText = ReadFile(repository, Taxonomy.BaselinePath);
        var baseline = Taxonomy.ReadBaseline(baselineText);
        if (baseline is null)
        {
            say($"{Taxonomy.BaselinePath} is not a baseline of the format \"{Taxonomy.BaselineFormat}\": put it right, or take it back from git.");
            return 1;
        }

        // Only --confirm takes the new ids in and confirms the counts of the workflows placed whole; a write of the page
        // and a check hold the baseline as it is, so that nobody's goal joins a task unlooked at.
        var held = confirm ? Taxonomy.Grown(taxonomy, walked, baseline) : baseline;
        var problems = new List<string>(Taxonomy.Problems(taxonomy, walked, [.. tasks.Select(task => task.Id)], inventory));
        problems.AddRange(Taxonomy.ReachDisagreements(taxonomy, [.. tasks.Select(task => (task.Id, task.Reach))]));
        problems.AddRange(Taxonomy.BaselineProblems(taxonomy, walked, held));
        foreach (var problem in problems)
        {
            say("taxonomy: " + problem);
        }

        if (problems.Count > 0)
        {
            say($"{Taxonomy.FilePath} does not hold: {problems.Count} line(s) above to correct, then run tools\\taxonomy.ps1 again.");
            return 1;
        }

        var page = Taxonomy.Page(taxonomy, walked, inventory, [.. tasks.Select(task => (task.Id, task.Title))], Reference.Pages(scripts, inventory));
        var ways = Taxonomy.WaysOf(walked, taxonomy.NamedSteps);
        var summary = $"{Taxonomy.Tasks(taxonomy).Count()} tasks, {ways.Count} goals of the scripts placed, {ways.Count(goal => goal.Unmatched.Count > 0)} with a step the walk does not match to a row of the inventory";
        var pagePath = Full(repository, Taxonomy.PagePath);
        if (check)
        {
            var current = File.Exists(pagePath) ? File.ReadAllText(pagePath).Replace("\r\n", "\n", StringComparison.Ordinal) : null;
            if (current != page)
            {
                say($"{Taxonomy.PagePath} is not what {Taxonomy.FilePath}, the scripts and the inventory give: run tools\\taxonomy.ps1 and commit the page.");
                return 1;
            }

            say($"{Taxonomy.FilePath} holds and {Taxonomy.PagePath} is current: {summary}.");
            return 0;
        }

        var newIds = held.Ids.Count - baseline.Ids.Count;
        var confirmedWhole = held.Whole.Count(whole => !baseline.Whole.Contains(whole));
        var written = Taxonomy.WriteBaseline(held);
        if (confirm && baselineText?.Replace("\r\n", "\n", StringComparison.Ordinal) != written)
        {
            File.WriteAllText(Full(repository, Taxonomy.BaselinePath), written.Replace("\n", "\r\n", StringComparison.Ordinal), new UTF8Encoding(false));
            say($"Wrote {Taxonomy.BaselinePath}: {newIds} id(s) taken in, {confirmedWhole} workflow(s) placed whole confirmed at their goals' count.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(pagePath)!);
        File.WriteAllText(pagePath, page.Replace("\n", "\r\n", StringComparison.Ordinal), new UTF8Encoding(false));
        say($"Wrote {Taxonomy.PagePath}: {summary}.");
        return 0;
    }

    /// <summary>The ids, titles and axKit's reach of the tasks' file; null when it is not JSON with a list of tasks.</summary>
    private static IReadOnlyList<(string Id, string Title, string Reach)>? ReadTasks(string? json)
    {
        if (json is null)
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("tasks", out var tasks) || tasks.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            return [.. tasks.EnumerateArray().Select(task => (Text(task, "id"), Text(task, "title"),
                task.TryGetProperty("axKit", out var axKit) && axKit.ValueKind == JsonValueKind.Object ? Text(axKit, "reach") : string.Empty))];
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;

    private static string? ReadFile(string repository, string path)
    {
        var full = Full(repository, path);
        return File.Exists(full) ? File.ReadAllText(full) : null;
    }

    private static string Full(string repository, string path) =>
        Path.Combine(repository, path.Replace('/', Path.DirectorySeparatorChar));
}
