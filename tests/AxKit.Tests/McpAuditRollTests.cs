using AxKit.Core;
using AxKit.Core.Mcp;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The log of axKit Tools rolls over like every other log (<see cref="LogRoll"/>): past a megabyte it becomes
/// <c>mcp-audit.old.log</c> and a new file begins with the line being written; a roll that cannot be made never loses the
/// line and never throws. Two windows that write at the same instant take the file's mutex in turn (docs/axKit/mcp.md
/// MC-6.6): no line is lost, the file is rolled once, and a wait has its end. Each test works in a folder of its own
/// under the temporary folder, and the app's own log is in one too; one reads docs/axKit/mcp.md for the longest wait it
/// gives.
/// </summary>
[Trait("Holds", "documents")]
[Collection(nameof(LogSwitch))]
public sealed class McpAuditRollTests : IDisposable
{
    private const string Invented = "2026-01-02 03:04:05  A client (a program)  axkit_apps  args 0123456789abcdef  done";

    private readonly string _logFolderBefore = Log.Directory;
    private readonly TempFolder _scratch = new("mcp-audit-roll-tests");

    /// <summary>
    /// A log of this test's own: one case reads the app's log, and the shared one of the test processes
    /// (<see cref="TestLog.Folder"/>) is written by every run at the same moment. The LogSwitch collection runs alone
    /// in its process, so that moving the log is seen by no other test of it.
    /// </summary>
    public McpAuditRollTests() => Log.UseFolder(_scratch.Path);

    public void Dispose()
    {
        Log.UseFolder(_logFolderBefore);
        _scratch.Dispose();
    }

    [Fact]
    public void A_full_log_becomes_the_old_one_and_a_new_one_starts_with_the_line()
    {
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");
        File.WriteAllText(path, new string('x', (int)LogRoll.Bytes + 1));

        McpAudit.Append(path, Invented);

        Assert.Equal(Invented + Environment.NewLine, File.ReadAllText(path));
        Assert.Equal(LogRoll.Bytes + 1, new FileInfo(Path.Combine(temp.Path, "mcp-audit.old.log")).Length);
    }

    [Fact]
    public void An_old_file_already_there_is_replaced()
    {
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");
        var old = Path.Combine(temp.Path, "mcp-audit.old.log");
        File.WriteAllText(old, "an older log");
        File.WriteAllText(path, new string('x', (int)LogRoll.Bytes + 1));

        McpAudit.Append(path, Invented);

        Assert.Equal(LogRoll.Bytes + 1, new FileInfo(old).Length);
    }

    [Fact]
    public void A_log_under_the_size_is_appended_to_as_it_is()
    {
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");

        McpAudit.Append(path, Invented);
        McpAudit.Append(path, Invented);

        Assert.Equal(Invented + Environment.NewLine + Invented + Environment.NewLine, File.ReadAllText(path));
        Assert.False(File.Exists(Path.Combine(temp.Path, "mcp-audit.old.log")));
    }

    [Fact]
    public void A_roll_that_cannot_be_made_leaves_the_line_written_and_throws_nothing()
    {
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");
        var old = Path.Combine(temp.Path, "mcp-audit.old.log");
        File.WriteAllText(old, "an older log");
        File.WriteAllText(path, new string('x', (int)LogRoll.Bytes + 1));

        // The old file is held by another process, as a window that is reading it would hold it.
        using (new FileStream(old, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            McpAudit.Append(path, Invented);
        }

        Assert.EndsWith(Invented + Environment.NewLine, File.ReadAllText(path));
        Assert.Equal("an older log", File.ReadAllText(old));
    }

    [Fact]
    public void A_roll_while_another_writer_has_the_file_open_loses_no_line_and_throws_nothing()
    {
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");
        File.WriteAllText(path, new string('x', (int)LogRoll.Bytes + 1));

        // The other writer holds the file as File.AppendAllText does (others may read it, none may move it).
        using (var other = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read))
        {
            LogRoll.IfFull(path);
            other.Write("the other writer's line\r\n"u8);
        }

        Assert.False(File.Exists(Path.Combine(temp.Path, "mcp-audit.old.log")));
        Assert.EndsWith("the other writer's line\r\n", File.ReadAllText(path));
    }

    [Fact]
    public void Two_windows_writing_at_once_lose_no_line()
    {
        // Each thread stands for a window: every Append opens its own handle of the named mutex, as a process does.
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");
        const int each = 200;
        using var start = new Barrier(2);
        var writers = Enumerable.Range(0, 2).Select(writer => new Thread(() =>
        {
            start.SignalAndWait();
            for (var i = 0; i < each; i++)
            {
                McpAudit.Append(path, $"writer {writer} line {i}");
            }
        })).ToList();
        writers.ForEach(thread => thread.Start());
        writers.ForEach(thread => thread.Join());

        var lines = File.ReadAllLines(path);
        Assert.Equal(2 * each, lines.Length);
        Assert.Equal(2 * each, lines.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Two_windows_that_find_the_file_full_at_once_roll_it_once_and_keep_the_old_file_whole()
    {
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");
        var old = Path.Combine(temp.Path, "mcp-audit.old.log");
        for (var round = 0; round < 10; round++)
        {
            File.WriteAllText(path, new string('x', (int)LogRoll.Bytes + 1));
            using var start = new Barrier(2);
            var writers = Enumerable.Range(0, 2).Select(writer => new Thread(() =>
            {
                start.SignalAndWait();
                McpAudit.Append(path, $"round {round} writer {writer}");
            })).ToList();
            writers.ForEach(thread => thread.Start());
            writers.ForEach(thread => thread.Join());

            Assert.Equal(LogRoll.Bytes + 1, new FileInfo(old).Length);
            Assert.Equal(2, File.ReadAllLines(path).Length);
        }
    }

    [Fact]
    public void A_wait_that_ends_without_the_mutex_writes_the_line_to_the_apps_own_log_and_goes_on()
    {
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");
        var line = "2026-01-02 03:04:05  A client (a program)  axkit_apps  args 0123456789abcdef  done " + Guid.NewGuid().ToString("N");
        using var held = new ManualResetEventSlim();
        using var letGo = new ManualResetEventSlim();
        var holder = new Thread(() =>
        {
            using var mutex = new Mutex(false, McpAudit.MutexName(path));
            mutex.WaitOne();
            held.Set();
            letGo.Wait();
            mutex.ReleaseMutex();
        });
        holder.Start();
        held.Wait();

        var watch = System.Diagnostics.Stopwatch.StartNew();
        McpAudit.Append(path, line, waitMilliseconds: 100);
        watch.Stop();
        letGo.Set();
        holder.Join();

        Assert.False(File.Exists(path));
        Assert.InRange(watch.ElapsedMilliseconds, 50, 5000);
        Assert.Contains(line, File.ReadAllText(Log.FilePath));
    }

    [Fact]
    public void Another_writer_of_the_shared_log_does_not_reach_the_apps_log_of_this_class()
    {
        // What a test run in another worktree does: it writes to the shared log all the while the case that reads the
        // app's log runs.
        var shared = Path.Combine(TestLog.Folder, Path.GetFileName(Log.FilePath));
        Assert.NotEqual(shared, Log.FilePath);
        Directory.CreateDirectory(TestLog.Folder);
        using var wrote = new ManualResetEventSlim();
        using var stop = new ManualResetEventSlim();
        var writer = new Thread(() =>
        {
            do
            {
                try
                {
                    File.AppendAllText(shared, "2026-01-01 00:00:00.000 INFO  [1] another run's line\r\n");
                    wrote.Set();
                }
                catch (IOException)
                {
                }
            }
            while (!stop.Wait(1));
        });
        writer.Start();
        try
        {
            Assert.True(wrote.Wait(10000));
            A_wait_that_ends_without_the_mutex_writes_the_line_to_the_apps_own_log_and_goes_on();
        }
        finally
        {
            stop.Set();
            writer.Join();
        }
    }

    [Fact]
    public void A_mutex_whose_holder_ended_is_taken_and_the_line_written()
    {
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");
        Mutex? left = null;
        var holder = new Thread(() =>
        {
            left = new Mutex(false, McpAudit.MutexName(path));
            left.WaitOne();
        });
        holder.Start();
        holder.Join();

        // Windows marks the mutex abandoned when the holder's thread has ended, which can be a moment after Join returns
        // on a loaded computer (GitHub's build of 0506231a found no line after 100 ms): the wait here is long, and a
        // mutex that is abandoned is taken at once, so the test is as quick as before where it passes.
        McpAudit.Append(path, Invented, waitMilliseconds: 10000);
        left?.Dispose();

        Assert.Equal(Invented + Environment.NewLine, File.ReadAllText(path));
    }

    [Fact]
    public void The_longest_wait_is_the_number_the_specification_gives()
    {
        var spec = File.ReadAllText(Path.Combine(AxKit.TestShared.SourceTexts.RepositoryRoot(), "docs", "axKit", "mcp.md"));

        Assert.Contains($"The wait for it is **{McpAudit.MutexWaitMilliseconds} ms** at the longest", spec, StringComparison.Ordinal);
    }

    [Fact]
    public void A_line_names_its_caller_by_kind_and_length_and_in_full_only_under_Detailed_log()
    {
        var when = new DateTime(2026, 1, 2, 3, 4, 5);
        var program = @"C:\tools\bin\claude.exe";
        var client = @"Claude (started from C:\work\notes.md)";
        var result = @"refused or failed: no file C:\work\secret.txt";

        var plain = McpAudit.Line(when, client, program, "axkit_open", "{}", result, detailed: false);
        Assert.Contains("(a .exe program, its name 10 characters)", plain, StringComparison.Ordinal);
        Assert.Contains("a .md file, its name 8 characters", plain, StringComparison.Ordinal);
        Assert.Contains("a .txt file, its name 10 characters", plain, StringComparison.Ordinal);
        Assert.DoesNotContain(@"C:\", plain, StringComparison.Ordinal);
        Assert.DoesNotContain("claude.exe", plain, StringComparison.Ordinal);

        var full = McpAudit.Line(when, client, program, "axkit_open", "{}", result, detailed: true);
        Assert.Contains($"({program})", full, StringComparison.Ordinal);
        Assert.Contains(@"C:\work\notes.md", full, StringComparison.Ordinal);
        Assert.Contains(@"C:\work\secret.txt", full, StringComparison.Ordinal);
    }

    [Fact]
    public void The_line_written_goes_through_the_named_form_with_the_switch()
    {
        var source = File.ReadAllText(Path.Combine(AxKit.TestShared.SourceTexts.RepositoryRoot(), "src", "AxKit.Core", "Mcp", "McpAudit.cs"));

        Assert.Contains("Line(DateTime.Now, client, program, tool, arguments, result, LogNames.Detailed)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void The_lines_form_is_unchanged()
    {
        var line = McpAudit.Line(new DateTime(2026, 1, 2, 3, 4, 5), "A client", "a program", "axkit_apps", "{}", "done");

        Assert.Equal($"2026-01-02 03:04:05  A client (a program)  axkit_apps  args {McpAudit.Hash("{}")}  done", line);
    }
}
