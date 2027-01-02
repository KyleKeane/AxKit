using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// What <c>tools/rules.ps1</c> prints, run by Windows PowerShell on the repository's own rules.json: the details of a
/// rule stand under it word for word, and the points of the details that name no check are counted and listed. The
/// tree itself is held by <see cref="RulesTreeTests"/>.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "procedure")]
public sealed class RulesScriptTests
{
    private static string[] Printed(params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "rules.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "rules.ps1 did not end");
        Assert.True(result.ExitCode == 0, result.Printed);
        return result.Printed.ReplaceLineEndings("\n").TrimEnd().Split('\n');
    }

    /// <summary>The details of each rule that has them, by its id.</summary>
    private static Dictionary<string, string> Details()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "docs", "axKit", "rules.json")));
        return document.RootElement.GetProperty("rules").EnumerateArray()
            .Where(rule => rule.TryGetProperty("details", out _))
            .ToDictionary(rule => rule.GetProperty("id").GetString()!, rule => rule.GetProperty("details").GetString()!, StringComparer.Ordinal);
    }

    [Fact]
    public void The_page_prints_the_details_of_every_rule_that_has_them()
    {
        var details = Details();
        var page = Printed();

        Assert.NotEmpty(details);
        Assert.All(details, rule => Assert.Single(page, line => line == "Details: " + rule.Value));
        Assert.Equal(details.Count, page.Count(line => line.StartsWith("Details: ", StringComparison.Ordinal)));
    }

    [Fact]
    public void The_points_of_the_details_that_name_no_check_are_counted_and_listed()
    {
        var gaps = Printed("-Gaps");
        var heading = Array.FindIndex(gaps, line => Regex.IsMatch(line, @"^## \d+ point\(s\) of the details name no check$"));
        Assert.True(heading >= 0, "the gaps do not say how many points name no check");
        var count = Regex.Match(gaps[heading], @"\d+").Value;
        var listed = gaps.Skip(heading + 2).TakeWhile(line => line.Length > 0)
            .Select(line => line[2..].Split(": "))
            .ToDictionary(parts => parts[0], parts => parts[1].Split(", "), StringComparer.Ordinal);

        Assert.Equal(count, $"{listed.Values.Sum(numbers => numbers.Length)}");
        Assert.Contains($" {count} point(s) of the details name no check", Assert.Single(Printed("-Check")), StringComparison.Ordinal);

        // A point that names nothing that looks like a check is listed; one that names a test class that is there is not.
        var classes = Directory.GetFiles(Path.Combine(SourceTexts.RepositoryRoot(), "tests"), "*Tests.cs", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension).ToHashSet(StringComparer.Ordinal);
        foreach (var (id, text) in Details())
        {
            var points = Regex.Split(text, @"(?:^|(?<=[.)""]) )(?=\d+\. )").Where(point => point.Length > 0).ToList();
            for (var number = 1; number <= points.Count; number++)
            {
                var point = points[number - 1];
                Assert.StartsWith($"{number}. ", point, StringComparison.Ordinal);
                var isListed = listed.TryGetValue(id, out var numbers) && numbers.Contains($"{number}");
                if (!Regex.IsMatch(point, @"Tests\b|\.ps1|\bG\d"))
                {
                    Assert.True(isListed, $"{id}, point {number} names no check and is not listed");
                }

                if (Regex.Matches(point, @"\b[A-Z]\w*Tests\b").Any(word => classes.Contains(word.Value)))
                {
                    Assert.False(isListed, $"{id}, point {number} names a test class and is listed");
                }
            }
        }
    }
}
