namespace AxClaude.Tests;

/// <summary>
/// Every window script that starts axClaude names the source it tests (docs/axClaude/stream-mode.md SM-9.1, the gate
/// G0 of docs/axChatLocal/claude-code-source.md section 4, 2026-12-01): the default became the stream that day, and every
/// script that had named nothing went on testing the screen only because it was given <c>--source screen</c>. A script
/// that names nothing would change source again, silently, with the next default. The starts are read as the runner
/// reads them (<see cref="ScriptStarts"/>: "start" or "launch", after an optional "iffound", split on any white space;
/// the second look at 07535342, L4).
/// </summary>
public class ScriptSourceTests
{
    [Fact]
    public void Every_script_that_starts_axClaude_names_its_source()
    {
        var root = SourceTexts.RepositoryRoot();
        var starts = ScriptStarts.Files(root)
            .SelectMany(file => ScriptStarts.Of(Path.GetRelativePath(root, file), File.ReadAllLines(file)))
            .Where(start => start.App == "claude")
            .ToList();
        var unnamed = starts.Where(start => ScriptStarts.Option(start, "--source") is not ("screen" or "stream")).ToList();

        Assert.True(starts.Count > 0, "No script starts axClaude: the check reads nothing.");
        Assert.True(unnamed.Count == 0, "These starts of axClaude name no source; add --source screen or --source stream before any --: " + string.Join(", ", unnamed));
    }

    [Theory]
    [InlineData("start claude {temp}\\a --source screen -- --model haiku", "claude", "screen")]
    [InlineData("iffound start claude {temp}\\a --source stream", "claude", "stream")]
    [InlineData("launch\tclaude  {temp}\\a   --source screen", "claude", "screen")]
    [InlineData("start claude {temp}\\a -- --source screen", "claude", null)]
    [InlineData("start down {temp}\\a.md", "down", null)]
    public void A_start_is_read_as_the_runner_reads_it(string line, string app, string? source)
    {
        var start = ScriptStarts.Read(line)!;
        Assert.Equal(app, start.App);
        Assert.Equal(source, ScriptStarts.Option(start, "--source"));
    }
}
