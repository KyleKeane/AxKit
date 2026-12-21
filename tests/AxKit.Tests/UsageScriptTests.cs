using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// <c>tools/usage.ps1</c>, on a made-up transcript of the test's own (a main conversation of two models and one
/// subagent, in lines of JSON with usage fields and no text): the sums by agent and by model, a record repeated for
/// one answer counted once, <c>-Since</c>, and a file that is no transcript refused. No real transcript is read.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "assistant")]
public sealed class UsageScriptTests
{
    private static string Line(string id, string model, string stamp, int input, int output, int written, int read) =>
        "{\"type\":\"assistant\",\"timestamp\":\"" + stamp + "\",\"message\":{\"id\":\"" + id + "\",\"model\":\"" + model
        + "\",\"usage\":{\"input_tokens\":" + input + ",\"cache_creation_input_tokens\":" + written + ",\"cache_read_input_tokens\":" + read
        + ",\"output_tokens\":" + output + "}}}";

    private static string Transcript(TempFolder folder)
    {
        var main = folder.File("session.jsonl", string.Join("\n",
            "{\"type\":\"user\",\"timestamp\":\"2026-12-01T09:00:00.000Z\"}",
            Line("msg_A", "claude-opus-4-7", "2026-12-01T10:00:00.000Z", 10, 5, 100, 1000),
            Line("msg_A", "claude-opus-4-7", "2026-12-01T10:00:01.000Z", 10, 7, 100, 1000),
            Line("msg_B", "claude-opus-4-7", "2026-12-02T10:00:00.000Z", 1, 1, 0, 0),
            Line("msg_C", "claude-sonnet-4-6", "2026-12-01T11:00:00.000Z", 3, 4, 5, 6)) + "\n");
        folder.File("session/subagents/agent-a1.jsonl",
            Line("msg_D", "claude-sonnet-4-6", "2026-12-03T10:00:00.000Z", 2, 20, 30, 40) + "\n");
        return main;
    }

    private static ProcessResult Run(params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        var first = new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "usage.ps1") };
        foreach (var argument in first.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "usage.ps1 did not end");
        return result;
    }

    /// <summary>The numbers of the line that starts with the agent and holds the model, from its calls on.</summary>
    private static string Numbers(string printed, string agent, string model)
    {
        var line = printed.ReplaceLineEndings("\n").Split('\n').Single(row =>
        {
            var parts = row.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 7 && parts[0] == agent && parts[1] == model;
        });
        return string.Join(" ", line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(2));
    }

    [Fact]
    public void The_sums_are_by_agent_and_by_model_and_one_answer_repeated_is_counted_once()
    {
        using var folder = new TempFolder("usage-script");

        var result = Run("-Transcript", Transcript(folder));

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("2 11 8 100 1000", Numbers(result.Printed, "main", "claude-opus-4-7"));
        Assert.Equal("1 3 4 5 6", Numbers(result.Printed, "main", "claude-sonnet-4-6"));
        Assert.Equal("1 2 20 30 40", Numbers(result.Printed, "agent-a1", "claude-sonnet-4-6"));
        Assert.Equal("2 5 24 35 46", Numbers(result.Printed, "all-agents", "claude-sonnet-4-6"));
        Assert.Equal("4 16 32 135 1046", Numbers(result.Printed, "sum", "all-models"));
    }

    [Fact]
    public void Since_counts_only_the_calls_from_that_time_on()
    {
        using var folder = new TempFolder("usage-script-since");

        var result = Run("-Transcript", Transcript(folder), "-Since", "2026-12-02T00:00:00Z");

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("1 1 1 0 0", Numbers(result.Printed, "main", "claude-opus-4-7"));
        Assert.DoesNotContain("msg_", result.Printed, StringComparison.Ordinal);
        Assert.Equal("2 3 21 30 40", Numbers(result.Printed, "sum", "all-models"));
    }

    [Fact]
    public void The_page_ends_with_the_conversations_size_and_the_agents_it_can_read_and_says_what_it_cannot()
    {
        using var folder = new TempFolder("usage-script-clear");

        var result = Run("-Transcript", Transcript(folder));

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("read 14 tokens in", result.Printed, StringComparison.Ordinal);
        Assert.Contains("the newest agent transcript was written", result.Printed, StringComparison.Ordinal);
        Assert.Contains("Not readable here:", result.Printed, StringComparison.Ordinal);
    }

    [Fact]
    public void A_folder_is_read_as_its_newest_transcript_and_a_file_that_is_no_transcript_is_refused()
    {
        using var folder = new TempFolder("usage-script-refuse");
        Transcript(folder);

        var viaFolder = Run("-Transcript", folder.Path);
        Assert.Equal(0, viaFolder.ExitCode);
        Assert.Contains("claude-opus-4-7", viaFolder.Printed, StringComparison.Ordinal);

        var other = folder.File("notes.jsonl", "a line of plain words\nand another\n");
        var refused = Run("-Transcript", other);
        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("no transcript of Claude Code", refused.Printed, StringComparison.Ordinal);
        Assert.DoesNotContain("plain words", refused.Printed, StringComparison.Ordinal);
    }
}
