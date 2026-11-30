using System.Diagnostics;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// <see cref="ChildJob"/>: the ids of its processes (<see cref="ChildJob.ProcessIds"/>, axChat's watchdog, docs/axChat/SPEC.md
/// CH-10.6), and its end. The program is Windows' own command interpreter, waiting on a standard input nobody writes.
/// </summary>
public sealed class ChildJobTests
{
    [Fact]
    public void A_job_lists_the_process_put_into_it_and_nothing_once_it_has_ended()
    {
        using var job = ChildJob.TryCreate();
        Assert.NotNull(job);
        Assert.Equal([], job!.ProcessIds() ?? [-1]);
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /c pause")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
        };
        using var process = Process.Start(start)!;
        try
        {
            Assert.True(job.Add(process));

            Assert.Contains(process.Id, job.ProcessIds() ?? []);

            job.Terminate();
            Assert.True(process.WaitForExit(10_000));
            Assert.Equal([], job.ProcessIds() ?? [-1]);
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
    public void A_closed_job_lists_nothing()
    {
        var job = ChildJob.TryCreate()!;
        job.Dispose();

        // Closed: empty, never null, which the watchdog would take as a list Windows did not give.
        Assert.Equal([], job.ProcessIds() ?? [-1]);
        Assert.Equal(0, job.Handle);
        Assert.False(job.Holds(Process.GetCurrentProcess().Handle));
    }

    [Fact]
    public void A_job_says_whether_a_process_is_in_it()
    {
        // axChat's start (the third look at its C3, M-a): a process created in the job is checked to be in it before it runs.
        using var job = ChildJob.TryCreate()!;
        Assert.NotEqual(0, job.Handle);
        using var process = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /c pause")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
        })!;
        try
        {
            Assert.False(job.Holds(process.Handle));
            Assert.True(job.Add(process));
            Assert.True(job.Holds(process.Handle));
        }
        finally
        {
            job.Terminate();
            process.WaitForExit(10_000);
        }
    }

    [Fact]
    public void A_job_of_more_processes_than_the_first_list_holds_is_listed_whole()
    {
        // The list starts with room for 16 ids and is asked again with more: a job of 20 is listed whole, never cut
        // short (the second look at axChat's C3, M4).
        using var job = ChildJob.TryCreate()!;
        var processes = new List<Process>();
        try
        {
            for (var i = 0; i < 20; i++)
            {
                var process = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /c pause")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                })!;
                processes.Add(process);
                Assert.True(job.Add(process));
            }

            var ids = job.ProcessIds();

            Assert.NotNull(ids);
            Assert.Subset(ids!.ToHashSet(), processes.Select(process => process.Id).ToHashSet());
        }
        finally
        {
            job.Terminate();
            foreach (var process in processes)
            {
                process.WaitForExit(10_000);
                process.Dispose();
            }
        }
    }
}
