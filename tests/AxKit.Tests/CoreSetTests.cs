using System.Text.Json;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The core set's file against the scripts (docs/axKit/core-set.json; docs/axKit/automation.md, The core set): every
/// goal it names is a <c># Goal:</c> title of the script it names, a script said to be live is one that needs the real
/// program (its <c># Needs:</c> line asks for no stand-in), and axChatCloud and axChatLocal have their sets.
/// </summary>
[Trait("Holds", "workflows")]
public sealed class CoreSetTests
{
    /// <summary>A goal of an app's core set: its words, the script and the title of the goal that holds it, and whether the script is live.</summary>
    private sealed record CoreGoal(string App, string Words, string Script, string Goal, bool Live);

    private static List<CoreGoal> Goals()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "core-set.json")));
        return [.. document.RootElement.GetProperty("apps").EnumerateArray().SelectMany(app => app.GetProperty("goals").EnumerateArray().Select(goal => new CoreGoal(
            app.GetProperty("app").GetString()!, goal.GetProperty("words").GetString()!, goal.GetProperty("script").GetString()!,
            goal.GetProperty("goal").GetString()!, goal.GetProperty("live").GetBoolean())))];
    }

    [Fact]
    public void AxChatCloud_has_its_core_set()
    {
        Assert.Contains(Goals(), goal => goal.App == Dispatch.Of(Dispatch.AxChatCloud).Name);
    }

    [Fact]
    public void AxChatLocal_has_its_core_set()
    {
        Assert.Contains(Goals(), goal => goal.App == Dispatch.Of(Dispatch.AxChatLocal).Name);
    }

    [Fact]
    public void Every_goal_it_names_is_a_goal_of_the_script_it_names()
    {
        var problems = new List<string>();
        foreach (var goal in Goals())
        {
            var path = Path.Combine(SourceTexts.RepositoryRoot(), goal.Script.Replace('/', Path.DirectorySeparatorChar));
            if (!goal.Script.StartsWith("tests/scripts/" + goal.App + "/", StringComparison.Ordinal) || !File.Exists(path))
            {
                problems.Add($"{goal.App}, {goal.Words}: no script {goal.Script} in the app's folder");
                continue;
            }

            var lines = File.ReadAllLines(path);
            if (!lines.Contains("# Goal: " + goal.Goal, StringComparer.Ordinal))
            {
                problems.Add($"{goal.App}, {goal.Words}: {goal.Script} has no goal \"{goal.Goal}\"");
            }

            // A script over a stand-in says so on its Needs line; a live one needs the real program.
            var standIn = lines.Any(line => line.StartsWith("# Needs: tools/AxAutomate", StringComparison.Ordinal));
            if (goal.Live == standIn)
            {
                problems.Add($"{goal.App}, {goal.Words}: {goal.Script} is {(standIn ? "a stand-in's script" : "live")}, and the file says {(goal.Live ? "live" : "not live")}");
            }
        }

        Assert.True(problems.Count == 0, "docs/axKit/core-set.json and the scripts differ: " + string.Join(" ", problems));
    }
}
