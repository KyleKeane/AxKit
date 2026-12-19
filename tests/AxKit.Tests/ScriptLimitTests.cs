using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// The one time limit of the tests that start a script (<c>tests/Shared/ScriptLimit.cs</c>): no test file passes 60 or
/// 120 seconds by hand to <c>ProcessRun.Run</c>, so that the number which failed v6.0.0's release run on a loaded
/// runner cannot come back. The files that keep a limit of their own are named below, each with its reason.
/// </summary>
[Trait("Holds", "procedure")]
public sealed class ScriptLimitTests
{
    /// <summary>The test files that may write the number by hand, each with why.</summary>
    private static readonly Dictionary<string, string> Exceptions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AxKit.Tests/GuardTests.cs"] = "its file is kept for the maintainer's approval (it names its own limit of a minute)",
        ["AxKit.Tests/ScriptLimitTests.cs"] = "this file names the pattern it looks for",
    };

    private static readonly Regex ByHand = new(@"ProcessRun\.Run\(.*TimeSpan\.FromSeconds\((60|120)\)", RegexOptions.CultureInvariant);

    [Fact]
    public void No_test_writes_the_limit_of_a_script_by_hand()
    {
        var root = SourceTexts.RepositoryRoot();
        var found = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "tests"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal))
            {
                continue;
            }

            var name = relative["tests/".Length..];
            if (Exceptions.ContainsKey(name))
            {
                continue;
            }

            var number = 0;
            foreach (var line in File.ReadLines(file))
            {
                number++;
                if (ByHand.IsMatch(line))
                {
                    found.Add($"{relative}:{number}");
                }
            }
        }

        Assert.True(found.Count == 0, "A start of a program waits for a limit written by hand; use ScriptLimit.ForOneStart: " + string.Join(", ", found));
    }

    [Fact]
    public void The_limit_is_far_above_a_slow_runners_start()
    {
        Assert.True(ScriptLimit.ForOneStart >= TimeSpan.FromMinutes(5));
    }
}
