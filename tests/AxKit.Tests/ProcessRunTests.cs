using System.Diagnostics;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The bundle's run of a program to its end (inventory item 3), with Windows' own small programs.</summary>
public class ProcessRunTests
{
    private static string System32(string name) => Path.Combine(Environment.SystemDirectory, name);

    /// <summary>
    /// The limit of a run whose program ends by itself: it only ends a run gone wrong, so it is long. 20 s was too
    /// short on 2026-12-06: in a push check beside two window script runs, a cmd that echoes one word had not ended.
    /// </summary>
    private static readonly TimeSpan Patient = TimeSpan.FromSeconds(120);

    /// <summary>
    /// How soon a run past its limit must be over: well before its program's own end (a ping of 60 s), and with room
    /// for a loaded computer, where ending the program and collecting its output took 11 s on 2026-12-06.
    /// </summary>
    private static readonly TimeSpan EndedInTime = TimeSpan.FromSeconds(40);

    /// <summary>
    /// What a run gave, for an assertion's message, so that a failing test says what was there (2026-12-03: two
    /// pushes were refused by these tests under load, and only the name of the test was kept). On one line, the line
    /// breaks of what was printed written as \r and \n.
    /// </summary>
    private static string Said(ProcessResult result, Stopwatch watch) =>
        $"printed \"{OneLine(result.Printed)}\", error \"{OneLine(result.Error)}\", TimedOut {result.TimedOut}, Finished {result.Finished}, exit code {result.ExitCode}, {watch.ElapsedMilliseconds} ms";

    private static string OneLine(string text) => text.Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);

    [Fact]
    public async Task The_output_and_the_exit_code_come_back()
    {
        var start = new ProcessStartInfo(SystemPrograms.Cmd);
        start.ArgumentList.Add("/d");
        start.ArgumentList.Add("/c");
        start.ArgumentList.Add("echo hello& exit 3");
        var result = await ProcessRun.RunAsync(start, [], Patient);
        Assert.False(result.TimedOut);
        Assert.Equal(3, result.ExitCode);
        Assert.Equal("hello", result.Output?.Trim());
    }

    [Fact]
    public async Task A_program_that_ends_without_reading_its_input_gives_its_words_and_exit_code()
    {
        // docs/axKit/repairs.json R-26: more input than a pipe holds, to a program that reads none of it and ends.
        var start = new ProcessStartInfo(SystemPrograms.Cmd);
        start.ArgumentList.Add("/d");
        start.ArgumentList.Add("/c");
        start.ArgumentList.Add("echo refused& exit 5");
        var line = new string('x', 4096);
        var result = await ProcessRun.RunAsync(start, [.. Enumerable.Repeat(line, 200)], Patient);
        Assert.False(result.TimedOut);
        Assert.Equal(5, result.ExitCode);
        Assert.Equal("refused", result.Output?.Trim());
    }

    [Fact]
    public async Task The_input_lines_reach_the_program()
    {
        // findstr prints the lines of its input that hold the text.
        var start = new ProcessStartInfo(System32("findstr.exe"));
        start.ArgumentList.Add("x");
        var result = await ProcessRun.RunAsync(start, ["x one", "two", "x three"], Patient);
        Assert.Equal(["x one", "x three"], (result.Output ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    [Fact]
    public async Task A_program_past_its_time_is_ended_and_said_so()
    {
        var start = new ProcessStartInfo(System32("ping.exe"));
        foreach (var argument in new[] { "-n", "60", "127.0.0.1" })
        {
            start.ArgumentList.Add(argument);
        }

        var watch = Stopwatch.StartNew();
        var result = ProcessRun.Run(start, [], TimeSpan.FromMilliseconds(500));
        var said = Said(result, watch);
        Assert.True(result.TimedOut, said);
        Assert.False(result.Finished, said);
        Assert.True(result.ExitCode == -1, said);
        Assert.True(watch.Elapsed < EndedInTime, said);
    }

    [Fact]
    public async Task A_program_past_its_time_keeps_what_it_printed_until_then()
    {
        // Review of 2026-11-27: a read cancelled at the limit threw its part away, so a run that timed out had
        // printed nothing, whatever it printed. The limit is the test's (2026-12-03): the program writes a marker file
        // as its last step before it waits, and the limit is ended only once the marker is there, so that nothing
        // asserted depends on how fast cmd started (a limit of 2 s failed on 2026-11-29 and one of 6 s on 2026-12-03,
        // in loaded test runs).
        using var temp = new TempFolder("processrun");
        var marker = Path.Combine(temp.Path, "printed.txt");
        var start = new ProcessStartInfo(SystemPrograms.Cmd) { Arguments = $"/d /c echo so far& echo oops 1>&2& echo x> \"{marker}\"& ping -n 40 127.0.0.1 >nul" };
        using var limit = new CancellationTokenSource();
        var watch = Stopwatch.StartNew();
        var run = ProcessRun.RunAsync(start, [], limit.Token, CancellationToken.None, started: null);
        var seen = await Until(() => File.Exists(marker));
        var ended = watch.ElapsedMilliseconds;
        limit.Cancel();
        var result = await run;
        var said = Said(result, watch) + $", the limit ended at {ended} ms, the marker {(seen ? "seen" : "not seen in 60 s")}";
        Assert.True(seen, said);
        Assert.True(result.TimedOut, said);
        Assert.False(result.Finished, said);
        Assert.True(result.Output is null, said);
        Assert.True(result.Printed.Trim() == "so far", said);
        Assert.True(result.Error.Trim() == "oops", said);
    }

    [Fact]
    public async Task A_program_that_ended_while_another_holds_its_output_gives_all_it_printed()
    {
        // The program ends with code 4 right after its marker; the ping it started inherits the output pipe and keeps
        // it open. The limit is the test's, ended once the marker is there and the program has ended (2 s failed on
        // 2026-11-30 and 6 s on 2026-12-03 as a time); the ping holds the pipe well past it, so the run ends at the
        // limit, not at the ping's end.
        using var temp = new TempFolder("processrun");
        var marker = Path.Combine(temp.Path, "printed.txt");
        var start = new ProcessStartInfo(SystemPrograms.Cmd) { Arguments = $"/d /c echo early& start /b ping -n 60 127.0.0.1 >nul& echo x> \"{marker}\"& exit 4" };
        using var limit = new CancellationTokenSource();
        Process? program = null;
        var watch = Stopwatch.StartNew();
        var run = ProcessRun.RunAsync(start, [], limit.Token, CancellationToken.None, process => program = process);
        var seen = await Until(() => File.Exists(marker) && program is { HasExited: true });
        var ended = watch.ElapsedMilliseconds;
        limit.Cancel();
        var result = await run;
        var after = watch.ElapsedMilliseconds - ended;
        var said = Said(result, watch) + $", the limit ended at {ended} ms, the marker and the end {(seen ? "seen" : "not seen in 60 s")}, the run ended {after} ms after the limit";
        Assert.True(seen, said);
        Assert.True(result.TimedOut, said);
        Assert.True(result.Finished, said);
        Assert.True(result.ExitCode == 4, said);
        Assert.True(result.Output?.Trim() == "early", said);
        Assert.True(after < 30_000, said);
        Assert.False(result.Stopped, said);
    }

    [Fact]
    public async Task A_limit_given_as_a_time_ends_the_run()
    {
        // The public overload's own clock, beside the two tests above, whose limit is theirs (2026-12-03).
        var start = new ProcessStartInfo(System32("ping.exe"));
        foreach (var argument in new[] { "-n", "60", "127.0.0.1" })
        {
            start.ArgumentList.Add(argument);
        }

        var watch = Stopwatch.StartNew();
        var result = await ProcessRun.RunAsync(start, [], TimeSpan.FromSeconds(1));
        var said = Said(result, watch);
        Assert.True(result.TimedOut, said);
        Assert.True(result.Stopped, said);
        Assert.True(watch.Elapsed < EndedInTime, said);
    }

    /// <summary>Waits until the condition holds, 60 s at most; whether it came to hold.</summary>
    private static async Task<bool> Until(Func<bool> condition)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.Elapsed > TimeSpan.FromSeconds(60))
            {
                return false;
            }

            await Task.Delay(20);
        }

        return true;
    }

    [Fact]
    public void A_run_ended_at_its_limit_is_stopped_and_one_that_finished_is_not()
    {
        Assert.True(new ProcessResult(-1, "part", string.Empty, TimedOut: true, Finished: false).Stopped);
        Assert.False(new ProcessResult(0, "all", string.Empty, TimedOut: true, Finished: true).Stopped);
        Assert.False(new ProcessResult(0, "all", string.Empty, TimedOut: false, Finished: true).Stopped);
    }

    /// <summary>
    /// A run ended at its time limit gives exit code -1 and a part of the output, which no caller may read as a
    /// result (review of 2026-11-27: git's runner read an empty output with exit code 0 as an empty status). The
    /// compiler holds the callers (the review's second pass: a test that read the sources for the word "Stopped"
    /// held nothing, since the word anywhere in a file satisfied it): the output of a stopped run is null, so a
    /// caller reads <see cref="ProcessResult.Output"/> only after it asked <see cref="ProcessResult.Stopped"/>,
    /// and a caller that reads it unasked does not build.
    /// </summary>
    [Fact]
    public void The_output_of_a_run_ended_at_its_limit_is_no_output_and_what_it_printed_is_kept_apart()
    {
        var stopped = new ProcessResult(-1, "part", "complaint", TimedOut: true, Finished: false);
        Assert.Null(stopped.Output);
        Assert.Equal("part", stopped.Printed);
        Assert.Equal("complaint", stopped.Error);
        Assert.NotEqual(0, stopped.ExitCode);

        // Finished, with its output held open by a program it started: the output is whole.
        var held = new ProcessResult(0, "all", string.Empty, TimedOut: true, Finished: true);
        Assert.Equal("all", held.Output);
        Assert.Equal("all", held.Printed);
        Assert.Equal("all", new ProcessResult(0, "all", string.Empty, TimedOut: false, Finished: true).Output);
    }

    /// <summary>The files that take what a run printed whatever became of it, each for its reason.</summary>
    private static readonly string[] MayTakeThePart =
    [
        // git's own result carries the stop on (GitResult.TimedOut, never Ok), and the window shows the part as git's words.
        Path.Combine("src", "AxGit.Core", "GitRunner.cs"),
        // An action's output is kept for the user to read, said as what the program wrote until its limit.
        Path.Combine("src", "AxTask", "TaskForm.Actions.cs"),
        Path.Combine("src", "AxKit.Core", "ProcessRun.cs"),
    ];

    /// <summary>
    /// The one way around the compiler's hold is <see cref="ProcessResult.Printed"/>, the part of a stopped run:
    /// it is taken in the places listed with their reasons and nowhere else under <c>src</c> and <c>tools</c>.
    /// </summary>
    [Fact]
    public void What_a_stopped_run_printed_is_taken_only_where_that_is_meant()
    {
        var root = SourceTexts.RepositoryRoot();
        var separator = Path.DirectorySeparatorChar;
        var offenders = new List<string>();
        foreach (var folder in new[] { "src", "tools" })
        {
            foreach (var file in Directory.GetFiles(Path.Combine(root, folder), "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(root, file);
                if (relative.Contains($"{separator}obj{separator}", StringComparison.Ordinal) || relative.Contains($"{separator}bin{separator}", StringComparison.Ordinal)
                    || MayTakeThePart.Contains(relative))
                {
                    continue;
                }

                if (File.ReadAllText(file).Contains(".Printed", StringComparison.Ordinal))
                {
                    offenders.Add(relative);
                }
            }
        }

        Assert.True(offenders.Count == 0, "What a run printed taken without asking whether it was stopped (ProcessResult.Printed); read Output after asking Stopped, or list the file here with its reason: " + string.Join(", ", offenders));
    }
}
