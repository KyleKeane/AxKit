using System.Diagnostics;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// <see cref="ChildJob"/>: a process put into it ends with it, and one Windows will not put into it is ended. The
/// programs are Windows' own: the command interpreter waiting on a standard input nobody writes, and, where a refusal
/// is to be shown ended, ping for a minute, which reads no input, so that only an end from outside ends it in time,
/// with the exit code of that end (<see cref="KilledCode"/>; ping's own is 0 or 1).
/// </summary>
public sealed class ChildJobTests
{
    /// <summary>The exit code of a process .NET's Kill ended (TerminateProcess with -1).</summary>
    private const int KilledCode = -1;

    /// <summary>
    /// The exit code Windows gives a program that was still starting when its console went (STATUS_DLL_INIT_FAILED):
    /// what a ping gets when the kill of the tree reached the command interpreters over it a moment before it
    /// reached the ping itself. Seen once on the loaded 7 GB computer (2026-12-14), when the tree was ended the moment
    /// the ping was there; it is now ended only after the ping wrote its first line.
    /// </summary>
    private const int StartCutShortCode = unchecked((int)0xC0000142);

    private static readonly string Cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");

    private static readonly string Ping = Path.Combine(Environment.SystemDirectory, "PING.EXE");

    private static Process Waiting() => Process.Start(new ProcessStartInfo(Cmd, "/d /c pause")
    {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardInput = true,
    })!;

    /// <summary>A minute of ping, nothing redirected: letting the process go ends nothing of it.</summary>
    private static Process Pinging() => Process.Start(new ProcessStartInfo(Ping, "-n 60 127.0.0.1")
    {
        UseShellExecute = false,
        CreateNoWindow = true,
    })!;

    /// <summary>The process named <paramref name="name"/> that <paramref name="parent"/> started, waited for up to ten seconds; null when none came.</summary>
    private static Process? ChildOf(Process parent, string name)
    {
        for (var tries = 0; tries < 200; tries++)
        {
            foreach (var candidate in Process.GetProcessesByName(name))
            {
                if (ThisProgram.ParentOf((uint)candidate.Id) == (uint)parent.Id)
                {
                    _ = candidate.SafeHandle;
                    return candidate;
                }

                candidate.Dispose();
            }

            Thread.Sleep(50);
        }

        return null;
    }

    /// <summary>Whether the file is there with something in it: what a program wrote into it has come.</summary>
    private static bool HasText(string path) => File.Exists(path) && new FileInfo(path).Length > 0;

    /// <summary>A second object for a running process by its id, its handle opened at once, so that its end and exit code can be read after it ended.</summary>
    private static Process Watch(int id)
    {
        var process = Process.GetProcessById(id);
        _ = process.SafeHandle;
        return process;
    }

    /// <summary>The exit code of a process found by its id (.NET gives one only for a process its own object started); its handle was opened while it ran (<see cref="Watch"/>).</summary>
    private static int ExitCodeOf(Process process) =>
        GetExitCodeProcess(process.SafeHandle, out var code) ? code : int.MinValue;

    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetExitCodeProcess(Microsoft.Win32.SafeHandles.SafeProcessHandle process, out int exitCode);

    /// <summary>Ended by the test itself where an assertion failed first: only processes this test started, by their handles.</summary>
    private static void EndLeft(params Process?[] processes)
    {
        foreach (var process in processes)
        {
            try
            {
                if (process is { HasExited: false })
                {
                    process.Kill();
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // Gone already.
            }
        }
    }

    [Fact]
    public void A_process_put_into_the_job_ends_when_the_job_is_ended()
    {
        using var job = ChildJob.TryCreate();
        Assert.NotNull(job);
        using var process = Waiting();
        try
        {
            Assert.True(job!.Add(process));

            job.Terminate();

            Assert.True(process.WaitForExit(10_000));
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }

    [Fact]
    public void A_process_put_into_the_job_ends_when_the_job_is_closed_and_a_closed_job_takes_none()
    {
        var job = ChildJob.TryCreate()!;
        using var process = Waiting();
        using var later = Waiting();
        try
        {
            Assert.True(job.Add(process));

            job.Dispose();

            Assert.True(process.WaitForExit(10_000));
            Assert.False(job.Add(later));
            job.Terminate();
            Assert.False(later.HasExited);
        }
        finally
        {
            foreach (var one in new[] { process, later })
            {
                if (!one.HasExited)
                {
                    one.Kill(entireProcessTree: true);
                }
            }
        }
    }

    /// <summary>
    /// Windows' own refusal of a running process: one already in a job is taken into another only when that one is
    /// empty or of its own nesting, so a job that holds a process of its own refuses it.
    /// </summary>
    [Fact]
    public void A_running_process_Windows_will_not_put_into_the_job_is_ended_let_go_and_its_start_fails()
    {
        using var first = ChildJob.TryCreate()!;
        using var other = ChildJob.TryCreate()!;
        using var held = Waiting();
        var process = Pinging();
        using var watch = Watch(process.Id);
        try
        {
            Assert.True(other.Add(held));
            Assert.True(first.Add(process));

            var refused = Assert.Throws<InvalidOperationException>(() => other.AddOrEnd(process));

            Assert.Equal(ChildJob.RefusedWords, refused.Message);
            Assert.True(watch.WaitForExit(10_000));
            Assert.Equal(KilledCode, ExitCodeOf(watch));
            // Let go: its handle and its pipes are closed, and the object names no process any more.
            Assert.Throws<InvalidOperationException>(() => process.HasExited);
        }
        finally
        {
            first.Terminate();
            other.Terminate();
        }
    }

    /// <summary>
    /// The whole tree: a command interpreter that started another, which started ping. Refused (a job closed before
    /// the start refuses every process), all three are ended, the grandchild too, which no job holds. The end comes
    /// only once ping has written its first line into a file: a ping that is still starting when the kill of the
    /// tree ends the console over it fails to start, and Windows shows that failure as a dialog on the user's screen
    /// (0xC0000142, seen from test runs in December 2026).
    /// </summary>
    [Fact]
    public void A_job_closed_before_the_start_refuses_and_the_process_is_ended_with_its_children_and_theirs()
    {
        using var temp = new TempFolder("childjob");
        var started = Path.Combine(temp.Path, "started.txt");
        var job = ChildJob.TryCreate()!;
        job.Dispose();
        var process = Process.Start(new ProcessStartInfo(Cmd, $"/d /c {Cmd} /d /c {Ping} -n 60 127.0.0.1 > \"{started}\"")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        })!;
        using var watch = Watch(process.Id);
        Process? child = null;
        Process? grandchild = null;
        try
        {
            child = ChildOf(watch, "cmd");
            Assert.NotNull(child);
            grandchild = ChildOf(child!, "PING");
            Assert.NotNull(grandchild);
            Assert.True(SpinWait.SpinUntil(() => HasText(started), TimeSpan.FromSeconds(30)), "ping wrote nothing in 30 s");

            var refused = Assert.Throws<InvalidOperationException>(() => job.AddOrEnd(process));

            Assert.Equal(ChildJob.RefusedWords, refused.Message);
            Assert.True(watch.WaitForExit(10_000));
            Assert.Equal(KilledCode, ExitCodeOf(watch));
            Assert.True(child!.WaitForExit(10_000));
            Assert.True(grandchild!.WaitForExit(10_000));
            // Ended by the kill itself; never by its own end, which is a minute away and has the code 0. A ping that
            // has written has started, so the code of a start cut short should no longer come; it is still taken,
            // since it too is an end from outside, and a failure on it would say only what Windows did.
            Assert.Contains(ExitCodeOf(grandchild), new[] { KilledCode, StartCutShortCode });
        }
        finally
        {
            EndLeft(grandchild, child, watch);
            child?.Dispose();
            grandchild?.Dispose();
        }
    }

    /// <summary>Windows takes no process that has ended: that is no failed start, and its own end stands.</summary>
    [Fact]
    public void A_process_that_ended_by_itself_before_it_was_put_in_is_no_failed_start()
    {
        using var job = ChildJob.TryCreate()!;
        using var process = Process.Start(new ProcessStartInfo(Cmd, "/d /c exit 3")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        })!;
        Assert.True(process.WaitForExit(10_000));
        Assert.False(job.Add(process));

        job.AddOrEnd(process);

        Assert.Equal(3, process.ExitCode);
    }

    /// <summary>
    /// As <see cref="ProcessRun"/>'s started callback (axTask's actions, Claude Code's sign-in, llama-server's help): the
    /// run throws the refusal, and the program it started is ended, not left running outside the job.
    /// </summary>
    [Fact]
    public async Task A_run_whose_program_the_job_refuses_fails_and_leaves_no_program_running()
    {
        var job = ChildJob.TryCreate()!;
        job.Dispose();
        Process? watch = null;
        // ping reads no input, so the run's closing of it ends nothing; only the end AddOrEnd gives ends it in time.
        var start = new ProcessStartInfo(Ping, "-n 60 127.0.0.1");
        try
        {
            var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => ProcessRun.RunAsync(start, [], TimeSpan.FromSeconds(90), CancellationToken.None, process =>
            {
                watch = Watch(process.Id);
                job.AddOrEnd(process);
            }));

            Assert.Equal(ChildJob.RefusedWords, refused.Message);
            Assert.NotNull(watch);
            Assert.True(watch!.WaitForExit(10_000));
            Assert.Equal(KilledCode, ExitCodeOf(watch));
        }
        finally
        {
            EndLeft(watch);
            watch?.Dispose();
        }
    }
}
