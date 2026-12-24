using System.Globalization;
using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// No test waits on the thread pool with a limit under a minute (the inventory of the errors of 2026-12-23, kind 7:
/// three tests that waited on a task of Task.Run for five or thirty seconds failed now and then while builders' test
/// runs kept the computer busy, mended in 0b0baf1e). A task handed to the pool starts when the pool has a thread for
/// it, which under load can be many seconds later, so a short limit on it measures the load and not the code. Read off
/// the test sources (every .cs under tests, the code of a line without its comment or strings): a wait, Wait or
/// WaitAsync, with a limit under sixty seconds on a task of Task.Run or Task.Factory.StartNew, inline or through a
/// variable the same file assigns one to. A limit that is itself under test is read on a thread of the test's own, or
/// the line says why it may stand with a comment "Pool wait:" on it or on the line above. The planted test shows each
/// shape found.
/// </summary>
[Trait("Holds", "procedure")]
public sealed class PoolWaitTests
{
    /// <summary>A variable given a task of the pool: its name.</summary>
    private static readonly Regex PoolTask = new(@"\bvar\s+(?<name>\w+)\s*=\s*(?:await\s+)?Task\.(?:Run|Factory\.StartNew)\(", RegexOptions.CultureInvariant);

    /// <summary>A wait with a limit: on Task.Run(...) itself or on a name, and its limit in seconds, milliseconds or a bare number of milliseconds.</summary>
    private static readonly Regex LimitedWait = new(
        @"(?:(?<inline>Task\.(?:Run|Factory\.StartNew)\([^;]*?\))|\b(?<name>\w+))\.(?:WaitAsync|Wait)\(\s*(?:(?:System\.)?TimeSpan\.From(?<unit>Seconds|Milliseconds)\(\s*(?<amount>[\d_]+)|(?<bare>[\d_]+)\s*\))",
        RegexOptions.CultureInvariant);

    /// <summary>The waits on the pool with a limit under a minute, as "file:line: the line", but those a "Pool wait:" comment judges.</summary>
    private static List<string> ShortPoolWaits(IEnumerable<(string File, string[] Lines)> sources)
    {
        var found = new List<string>();
        foreach (var (file, lines) in sources)
        {
            var pooled = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < lines.Length; i++)
            {
                var code = WriteSites.CodeOf(lines[i]);
                foreach (Match task in PoolTask.Matches(code))
                {
                    pooled.Add(task.Groups["name"].Value);
                }

                foreach (Match wait in LimitedWait.Matches(code))
                {
                    if (!wait.Groups["inline"].Success && !pooled.Contains(wait.Groups["name"].Value))
                    {
                        continue;
                    }

                    var amount = double.Parse((wait.Groups["bare"].Success ? wait.Groups["bare"].Value : wait.Groups["amount"].Value).Replace("_", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);
                    var seconds = wait.Groups["unit"].Value == "Seconds" ? amount : amount / 1000;
                    var judged = WriteSites.CommentOf(lines[i]).Contains("Pool wait:", StringComparison.Ordinal)
                        || (i > 0 && WriteSites.CommentOf(lines[i - 1]).Contains("Pool wait:", StringComparison.Ordinal));
                    if (seconds < 60 && !judged)
                    {
                        found.Add($"{file}:{i + 1}: {lines[i].Trim()}");
                    }
                }
            }
        }

        return found;
    }

    [Fact]
    public void No_test_waits_on_the_thread_pool_with_a_limit_under_a_minute()
    {
        var found = ShortPoolWaits(WriteSites.Sources(SourceTexts.RepositoryRoot(), "tests"));

        Assert.True(found.Count == 0, "A wait on a task of the thread pool with a limit under a minute fails under load (0b0baf1e): read on a thread of the test's own, wait two minutes (a hang alone reaches it), or say why with a comment \"Pool wait:\":\n" + string.Join("\n", found));
    }

    [Fact]
    public void A_short_wait_on_the_pool_inline_or_through_a_variable_is_found_and_a_long_or_judged_one_is_not()
    {
        string[] lines =
        [
            "        Assert.Equal(-1, await Task.Run(server.ReadByte).WaitAsync(TimeSpan.FromSeconds(30)));",
            "        var read = Task.Run(() => server.ReadLine());",
            "        Assert.Equal(\"state\", await read.WaitAsync(TimeSpan.FromSeconds(5)));",
            "        var started = Task.Factory.StartNew(Work);",
            "        Assert.True(started.Wait(2000));",
            "        Assert.True(started.Wait(System.TimeSpan.FromMilliseconds(500)));",
            "        await read.WaitAsync(TimeSpan.FromMinutes(2));",
            "        await read.WaitAsync(TimeSpan.FromSeconds(120));",
            "        await other.WaitAsync(TimeSpan.FromSeconds(5));",
            "        // Pool wait: the limit is what the test measures, on a thread of its own.",
            "        await read.WaitAsync(TimeSpan.FromSeconds(1));",
            "        // await read.WaitAsync(TimeSpan.FromSeconds(3)); in a comment is none",
        ];

        Assert.Equal(
            [
                "tests/Planted.cs:1: Assert.Equal(-1, await Task.Run(server.ReadByte).WaitAsync(TimeSpan.FromSeconds(30)));",
                "tests/Planted.cs:3: Assert.Equal(\"state\", await read.WaitAsync(TimeSpan.FromSeconds(5)));",
                "tests/Planted.cs:5: Assert.True(started.Wait(2000));",
                "tests/Planted.cs:6: Assert.True(started.Wait(System.TimeSpan.FromMilliseconds(500)));",
            ],
            ShortPoolWaits([("tests/Planted.cs", lines)]));
    }
}
