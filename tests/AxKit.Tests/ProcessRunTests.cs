using System.Diagnostics;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>The bundle's run of a program to its end, with Windows' own small programs.</summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "access-layer")]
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
    /// What a run gave, for an assertion's message, so that a failing test says what was there, not its name alone
    /// (measured 2026-12-03: two pushes refused by these tests under load). On one line, the line breaks of what was
    /// printed written as \r and \n.
    /// </summary>
    internal static string Said(ProcessResult result, Stopwatch watch) =>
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
        Assert.False(result.Cut);
    }

    [Fact]
    public async Task A_program_that_ends_without_reading_its_input_gives_its_words_and_exit_code()
    {
        // More input than a pipe holds, to a program that reads none of it and ends.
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
        // Were the output taken in one read to the end, cancelled at the limit, its part would be thrown away, and a
        // run that timed out would have printed nothing, whatever it printed. The limit is the test's: the program
        // prints, then waits on a ping whose lines go into a marker file, and the limit is ended only once the ping has
        // written there, so that nothing asserted depends on how fast cmd started (a limit of 2 s failed on 2026-11-29
        // and one of 6 s on 2026-12-03, in loaded test runs), and the end never meets a ping still starting, which
        // fails then and shows Windows' dialog of a failed start on the user's screen (0xC0000142).
        using var temp = new TempFolder("processrun");
        var marker = Path.Combine(temp.Path, "printed.txt");
        var start = new ProcessStartInfo(SystemPrograms.Cmd) { Arguments = $"/d /c echo so far& echo oops 1>&2& ping -n 40 127.0.0.1 > \"{marker}\"" };
        using var limit = new CancellationTokenSource();
        var watch = Stopwatch.StartNew();
        var run = ProcessRun.RunAsync(start, [], limit.Token, CancellationToken.None, started: null);
        var seen = await Until(() => File.Exists(marker) && new FileInfo(marker).Length > 0);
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

    /// <summary>
    /// A read that is ended stops while another program still holds its pipe open: its thread does not wait for the
    /// pipe's end, which a program outside a run's tree can put off for as long as it lives. cmd prints, leaves a ping
    /// holding the output for ten minutes and ends; only the test ends the ping. The read is ended once it has what
    /// was printed, and must stop well before the ping would end.
    /// </summary>
    [Fact]
    public async Task A_read_that_is_ended_stops_while_its_pipe_is_still_held_open()
    {
        var start = new ProcessStartInfo(SystemPrograms.Cmd)
        {
            Arguments = "/d /c echo early& start /b ping -n 600 127.0.0.1 >nul& exit 4",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
        };
        using var program = Process.Start(start)!;
        var text = new ProcessRun.KeptOutput(int.MaxValue);
        using var end = new CancellationTokenSource();
        try
        {
            var read = ProcessRun.ReadAsync(program.StandardOutput, text, end.Token);
            var printed = await Until(() => Read(text).Contains("early", StringComparison.Ordinal));
            await program.WaitForExitAsync();
            end.Cancel();
            var stopped = await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(60))) == read;
            var said = $"read \"{Read(text).Trim()}\", printed {(printed ? "seen" : "not seen in 60 s")}, the read {(stopped ? "stopped" : "still reading 60 s after it was ended")}";
            Assert.True(printed, said);
            Assert.True(stopped, said);
            Assert.True(read.IsCompletedSuccessfully, said);
            Assert.Equal("early", Read(text).Trim());
        }
        finally
        {
            program.Kill(entireProcessTree: true);
        }
    }

    private static string Read(ProcessRun.KeptOutput text)
    {
        lock (text)
        {
            return text.Text.ToString();
        }
    }

    /// <summary>
    /// A run with a limit of characters kept keeps the beginning of each output and says that it was cut; the rest is
    /// still read, so a program that prints more than a pipe holds is not held by it and comes to its own end. A run
    /// without the limit is never cut.
    /// </summary>
    [Fact]
    public async Task A_run_with_a_most_kept_keeps_the_beginning_of_each_output_and_says_it_was_cut()
    {
        // About 130 KB on the output, more than a pipe holds; a few characters on the error output.
        var start = new ProcessStartInfo(SystemPrograms.Cmd) { Arguments = "/d /c echo abcdefgh 1>&2& for /l %i in (1,1,3000) do @echo 0123456789012345678901234567890123456789" };
        var watch = Stopwatch.StartNew();

        var result = await ProcessRun.RunAsync(start, [], Patient, most: 5);

        var said = Said(result, watch) + $", cut {result.Cut}";
        Assert.True(!result.TimedOut && result.Finished, said);
        Assert.True(result.ExitCode == 0, said);
        Assert.True(result.Cut, said);
        Assert.True(result.Output == "01234", said);
        Assert.True(result.Error == "abcde", said);

        var whole = await ProcessRun.RunAsync(new ProcessStartInfo(SystemPrograms.Cmd) { Arguments = "/d /c echo hello" }, [], Patient, most: 1000);
        Assert.False(whole.Cut);
        Assert.Equal("hello", whole.Output?.Trim());
    }

    [Fact]
    public async Task A_limit_given_as_a_time_ends_the_run()
    {
        // The public overload's own clock, beside the tests whose limit is their own.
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
    /// result (read as one, git's runner would take an empty output with exit code 0 for an empty status). The
    /// compiler holds the callers (a test that read the sources for the word "Stopped" would hold nothing, since the
    /// word anywhere in a file would satisfy it): the output of a stopped run is null, so a caller reads
    /// <see cref="ProcessResult.Output"/> only after it asked <see cref="ProcessResult.Stopped"/>, and a caller that
    /// reads it unasked does not build.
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

/// <summary>Tests that take the thread pool's threads for their length: run alone, after the others.</summary>
[CollectionDefinition(nameof(ThreadPoolTaken), DisableParallelization = true)]
public sealed class ThreadPoolTaken;

/// <summary>The run of a program in a process whose thread pool has no thread to spare.</summary>
[Collection(nameof(ThreadPoolTaken))]
public class ProcessRunStarvedTests
{
    /// <summary>
    /// A program that ended while another holds its output gives all it printed, however busy the pool is. The program
    /// prints, ends with code 4 right after its marker, and leaves a ping that inherits the output pipe and keeps it
    /// open for a minute. The limit is the test's, ended once the marker is there and the program has ended, so that
    /// nothing asserted depends on how fast the computer started the program; a run that waited for the pipe's end
    /// would come to its own end and say no timeout. The pool is held to a few threads more than its least and kept
    /// busy with short pieces of work that queue themselves again on its common queue: work on that queue goes round,
    /// so that the run's own steps go on, while work a pool thread queued for itself waits as long as the common
    /// queue is not empty. The run is started on a pool thread that is then held for the test's length, so that a
    /// read that waits on the pool (.NET's asynchronous read of the pipe) gets no thread in all that time and the run
    /// ends at its limit with nothing printed.
    /// </summary>
    [Fact]
    public async Task What_a_program_printed_comes_back_while_the_thread_pool_has_no_thread_to_spare()
    {
        using var temp = new TempFolder("processrun");
        var marker = Path.Combine(temp.Path, "printed.txt");
        var start = new ProcessStartInfo(SystemPrograms.Cmd) { Arguments = $"/d /c echo early& start /b ping -n 60 127.0.0.1 >nul& echo x> \"{marker}\"& exit 4" };
        ThreadPool.GetMinThreads(out var leastWorkers, out _);
        ThreadPool.GetMaxThreads(out var mostWorkers, out var mostPorts);
        var workers = leastWorkers + 8;
        using var busy = new CancellationTokenSource();
        using var hold = new ManualResetEventSlim();
        using var started = new ManualResetEventSlim();
        using var limit = new CancellationTokenSource();
        Task<ProcessResult>? run = null;
        Process? program = null;
        var watch = Stopwatch.StartNew();
        bool seen;
        bool ended;
        long limitEnded;
        Assert.True(ThreadPool.SetMaxThreads(workers, mostPorts));
        try
        {
            for (var i = 0; i < 4 * workers; i++)
            {
                ThreadPool.QueueUserWorkItem(Busy, busy.Token);
            }

            ThreadPool.QueueUserWorkItem(_ =>
            {
                run = ProcessRun.RunAsync(start, [], limit.Token, CancellationToken.None, process => program = process);
                started.Set();
                hold.Wait();
            });
            Assert.True(started.Wait(TimeSpan.FromSeconds(60)), "The run was not started on a pool thread in 60 s.");
            // The program's end is waited for on its handle, never asked of the process object here: asked on this
            // thread, which may be one of the pool's, the object raises its Exited event on it, and the run's next
            // step would be queued to this thread, which the test holds.
            using var end = new ProcessEnd(program!);
            seen = SpinWait.SpinUntil(() => File.Exists(marker), TimeSpan.FromSeconds(60)) && end.WaitOne(TimeSpan.FromSeconds(60));
            limitEnded = watch.ElapsedMilliseconds;
            ThreadPool.QueueUserWorkItem(_ => limit.Cancel());
            // Waited for on this thread, without the pool, which the test holds.
            ended = ((IAsyncResult)run!).AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(60));
        }
        finally
        {
            busy.Cancel();
            hold.Set();
            ThreadPool.SetMaxThreads(mostWorkers, mostPorts);
        }

        var result = await run!;
        var said = ProcessRunTests.Said(result, watch) + $", the limit ended at {limitEnded} ms, the marker and the end {(seen ? "seen" : "not seen in 60 s")}, the run {(ended ? "ended while the pool was busy" : "not ended in 60 s")}";
        Assert.True(seen, said);
        Assert.True(ended, said);
        Assert.True(result.TimedOut, said);
        Assert.True(result.Finished, said);
        Assert.True(result.ExitCode == 4, said);
        Assert.True(result.Output?.Trim() == "early", said);
        Assert.False(result.Stopped, said);
    }

    /// <summary>A program's end as a handle to wait on, without its process object.</summary>
    private sealed class ProcessEnd : WaitHandle
    {
        public ProcessEnd(Process process) => SafeWaitHandle = new Microsoft.Win32.SafeHandles.SafeWaitHandle(process.Handle, ownsHandle: false);
    }

    /// <summary>A short piece of work that queues itself again on the pool's common queue until the token is cancelled.</summary>
    private static void Busy(object? state)
    {
        var token = (CancellationToken)state!;
        Thread.Sleep(5);
        if (!token.IsCancellationRequested)
        {
            ThreadPool.QueueUserWorkItem(Busy, token);
        }
    }
}
