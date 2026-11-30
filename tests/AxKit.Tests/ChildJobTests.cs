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
        Assert.Empty(job!.ProcessIds());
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

            Assert.Contains(process.Id, job.ProcessIds());

            job.Terminate();
            Assert.True(process.WaitForExit(10_000));
            Assert.Empty(job.ProcessIds());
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

        Assert.Empty(job.ProcessIds());
    }
}
