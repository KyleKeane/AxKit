using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The benchmark (docs/axKit/benchmark.json, joined with the hierarchy of goals, the goals' counts and the record into
/// docs/why/benchmark.json and benchmark.md by tools/benchmark.ps1): every path names a task of the hierarchy that axKit
/// reaches in whole or in part and goals that docs/axKit/goal-counts.json holds, the table has a row for every task of
/// the hierarchy, the levels are the closed six, the three numbers of the estimate are held by the data alone, and the
/// table agrees with the data for one task computed here.
/// </summary>
[Trait("Holds", "documents")]
public sealed class BenchmarkTests
{
    private static JsonDocument Read(params string[] path) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine([SourceTexts.RepositoryRoot(), .. path])));

    private static string Text(JsonElement entry, string name) =>
        entry.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : string.Empty;

    private static Dictionary<string, JsonElement> Counted(JsonElement counts)
    {
        var byGoal = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var goal in counts.GetProperty("goals").EnumerateArray())
        {
            byGoal.TryAdd(Text(goal, "workflow") + "\n" + Text(goal, "goal"), goal.Clone());
        }

        return byGoal;
    }

    /// <summary>The reach of every task of the hierarchy (docs/axKit/taxonomy.json), by its id.</summary>
    private static Dictionary<string, string> Reaches()
    {
        using var taxonomy = Read("docs", "axKit", "taxonomy.json");
        return taxonomy.RootElement.GetProperty("activities").EnumerateArray()
            .SelectMany(activity => activity.GetProperty("goals").EnumerateArray())
            .SelectMany(goal => goal.GetProperty("tasks").EnumerateArray())
            .ToDictionary(task => Text(task, "id"), task => Text(task, "reach"), StringComparer.Ordinal);
    }

    [Fact]
    public void Every_path_names_a_task_axKit_reaches_and_goals_that_are_counted()
    {
        using var bench = Read("docs", "axKit", "benchmark.json");
        using var counts = Read("docs", "axKit", "goal-counts.json");
        var reach = Reaches();
        var counted = Counted(counts.RootElement);
        var problems = new List<string>();
        var paths = bench.RootElement.GetProperty("paths").EnumerateArray().ToList();
        Assert.NotEmpty(paths);
        foreach (var path in paths)
        {
            var id = Text(path, "task");
            if (!reach.TryGetValue(id, out var how))
            {
                problems.Add($"{id}: no task of taxonomy.json");
            }
            else if (how is not ("reaches" or "in part"))
            {
                problems.Add($"{id}: a path for a task no window script walks ({how})");
            }
            else if (how == "in part" && Text(path, "covers").Trim().Length == 0)
            {
                problems.Add($"{id}: reached in part and its path says not which part it covers");
            }

            foreach (var goal in path.GetProperty("goals").EnumerateArray())
            {
                if (!counted.ContainsKey(Text(goal, "workflow") + "\n" + Text(goal, "goal")))
                {
                    problems.Add($"{id}: the goal '{Text(goal, "goal")}' of '{Text(goal, "workflow")}' is not in goal-counts.json");
                }
            }
        }

        Assert.Empty(problems);
        // Each task once, and the table has a row for every task of the hierarchy, in its order.
        Assert.Equal(paths.Count, paths.Select(path => Text(path, "task")).Distinct(StringComparer.Ordinal).Count());
        using var table = Read("docs", "why", "benchmark.json");
        Assert.Equal(reach.Keys, table.RootElement.GetProperty("tasks").EnumerateArray().Select(row => Text(row, "id")));
    }

    [Fact]
    public void The_levels_are_the_closed_six_and_no_person_s_run_is_written_by_a_script()
    {
        using var bench = Read("docs", "axKit", "benchmark.json");
        var root = bench.RootElement;
        var levels = root.GetProperty("levels").EnumerateArray().ToList();
        Assert.Equal([0, 1, 2, 3, 4, 5], levels.Select(level => level.GetProperty("number").GetInt32()));
        Assert.Equal(["No path", "A part", "The whole task", "Written and counted", "Tested", "Done by a person"], levels.Select(level => Text(level, "name")));
        Assert.All(levels, level => Assert.NotEmpty(Text(level, "what")));
        Assert.True(root.GetProperty("levelsConfirmed").ValueKind is JsonValueKind.True or JsonValueKind.False);
        Assert.True(root.GetProperty("parametersConfirmed").ValueKind is JsonValueKind.True or JsonValueKind.False);
        Assert.InRange(root.GetProperty("rules").GetArrayLength(), 5, 8);
        Assert.Equal(JsonValueKind.Array, root.GetProperty("personRuns").ValueKind);

        // The table holds no level the script may not give: 5 is a person's run alone.
        using var table = Read("docs", "why", "benchmark.json");
        Assert.All(table.RootElement.GetProperty("tasks").EnumerateArray(), row => Assert.InRange(row.GetProperty("level").GetInt32(), 0, 4));
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "tools", "benchmark.ps1"));
        Assert.DoesNotContain("level = 5", script, StringComparison.Ordinal);
    }

    /// <summary>
    /// The three numbers of the formula are the data's: neither the counting in AxAutomate nor any script of tools, nor
    /// this test, writes one of them.
    /// </summary>
    [Fact]
    public void No_number_of_the_formula_is_held_outside_the_data()
    {
        using var bench = Read("docs", "axKit", "benchmark.json");
        var parameters = bench.RootElement.GetProperty("parameters");
        var numbers = new[] { "secondsPerKey", "secondsToTakeIn", "wordsPerMinute" }
            .Select(name => parameters.GetProperty(name).GetProperty("value").GetDouble().ToString(CultureInfo.InvariantCulture))
            .ToList();
        var repository = SourceTexts.RepositoryRoot();
        var files = Directory.GetFiles(Path.Combine(repository, "tools"), "*.ps1", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(repository, "tools", "AxAutomate"), "*.cs", SearchOption.AllDirectories))
            .Concat(Directory.GetFiles(Path.Combine(repository, "src", "AxAutomate.Core"), "*.cs", SearchOption.AllDirectories))
            .Append(Path.Combine(repository, "tests", "AxKit.Tests", "BenchmarkTests.cs"))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
        var problems = new List<string>();
        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            foreach (var number in numbers)
            {
                if (Regex.IsMatch(text, @"(?<![\d.])" + Regex.Escape(number) + @"(?![\d])"))
                {
                    problems.Add($"{Path.GetRelativePath(repository, file)}: {number}");
                }
            }
        }

        Assert.Empty(problems);
    }

    /// <summary>One task's row computed here from the data alone: a task reached in part, its path's counts and the formula.</summary>
    [Fact]
    public void The_table_agrees_with_the_data_for_one_task_computed_here()
    {
        const string Id = "files.find.half-remembered";
        using var bench = Read("docs", "axKit", "benchmark.json");
        using var counts = Read("docs", "axKit", "goal-counts.json");
        using var table = Read("docs", "why", "benchmark.json");
        var counted = Counted(counts.RootElement);
        var path = bench.RootElement.GetProperty("paths").EnumerateArray().Single(entry => Text(entry, "task") == Id);
        var goals = path.GetProperty("goals").EnumerateArray().Select(goal => counted[Text(goal, "workflow") + "\n" + Text(goal, "goal")]).ToList();
        var keys = goals.Sum(goal => goal.GetProperty("keys").GetInt32());
        var announcements = goals.Sum(goal => goal.GetProperty("announcements").GetInt32());
        var words = goals.Sum(goal => goal.GetProperty("words").GetInt32());
        var parameters = bench.RootElement.GetProperty("parameters");
        double Value(string name) => parameters.GetProperty(name).GetProperty("value").GetDouble();
        var seconds = Math.Round(keys * Value("secondsPerKey") + announcements * Value("secondsToTakeIn") + words * 60 / Value("wordsPerMinute"), 1, MidpointRounding.AwayFromZero);

        var row = table.RootElement.GetProperty("tasks").EnumerateArray().Single(entry => Text(entry, "id") == Id);
        // Reached in part: the level stays 1, and the counts are the part's.
        Assert.Equal(1, row.GetProperty("level").GetInt32());
        Assert.Equal(Text(path, "covers"), Text(row, "part"));
        Assert.Equal(goals.Count, row.GetProperty("goals").GetArrayLength());
        Assert.Equal(keys, row.GetProperty("keys").GetInt32());
        Assert.Equal(announcements, row.GetProperty("announcements").GetInt32());
        Assert.Equal(words, row.GetProperty("words").GetInt32());
        Assert.Equal(seconds, row.GetProperty("seconds").GetDouble(), 3);
        Assert.Equal("files", Text(row, "activity"));
    }
}
