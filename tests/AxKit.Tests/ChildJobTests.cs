using System.Diagnostics;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// <see cref="ChildJob"/>: a process put into it ends with it. The program is Windows' own command interpreter,
/// waiting on a standard input nobody writes.
/// </summary>
public sealed class ChildJobTests
{
    private static Process Waiting() => Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), "/d /c pause")
    {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardInput = true,
    })!;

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
}
