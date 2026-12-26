using System.Diagnostics;
using AxAutomate.Core;

namespace AxAutomate.Tests;

/// <summary>
/// What the end of a run ends (docs/axKit/automation.md, "Nothing of the run left running"; <c>Run.Sweep</c>): a process
/// of the run's program file whose starter ended during the run, as the hidden launcher an axTemplate browser starts
/// outlives a script's close of the browser. At the end it descends from no process of the run, and it has no window on
/// the run's desktop; the run read it before a step, and so it ends with the run.
/// </summary>
public sealed class SweepTests
{
    [Fact]
    public void A_process_whose_starter_ended_during_the_run_ends_with_the_run()
    {
        // A program file of the test's own, a copy of cmd.exe, so that the sweep can reach no other process.
        // The folder goes after the finally below has ended what is left of the program.
        using var temp = new TempFolder("axautomate-sweep");
        var folder = temp.Path;
        var program = Path.Combine(folder, "cmd.exe");
        File.Copy(AxKit.Core.SystemPrograms.Cmd, program);
        Process? second = null;
        try
        {
            var run = new Run(program, folder);
            // The starter starts the program again in the background, without a window, then waits on its input and
            // ends when the test closes it, after the run's step: an event the test makes, never a fixed time (a starter
            // that lived five seconds by a ping, waited on for fifteen, failed once on GitHub's loaded runner, the build
            // of 208c6557, 2026-12-25). The second lives a minute.
            var start = new ProcessStartInfo(program, $"/d /c start \"\" /b \"{program}\" /d /c \"ping -n 60 127.0.0.1 >nul\" & set /p line=")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
            };
            using var starter = Process.Start(start)!;
            second = WaitForSecond(program, starter.Id);
            Assert.True(second is not null, "the starter started no second process");

            // A step of the run, while the starter lives; then the starter ends, and the second has no parent of the run.
            Assert.False(starter.HasExited, "the starter ended before the run's step");
            Assert.True(run.Step("wait 1").Ok);
            // Its input closed, the starter's set /p reads the end and the starter ends at once; the minute is only a
            // bound on a hang, never a time the test depends on.
            starter.StandardInput.Close();
            Assert.True(starter.WaitForExit(60_000), "the starter did not end when its input closed");
            run.Finish();

            Assert.True(second.WaitForExit(10_000), "the second process outlived the run");
            Assert.Contains(run.Swept, line => line.StartsWith($"ended process {second.Id},", StringComparison.Ordinal));
        }
        finally
        {
            if (second is { HasExited: false })
            {
                second.Kill(entireProcessTree: true);
                second.WaitForExit(5_000);
            }

            second?.Dispose();
        }
    }

    /// <summary>
    /// The process of the program file that is not the starter, within half a minute (a first start of a program file
    /// new to the computer can wait on its scan); null when none came.
    /// </summary>
    private static Process? WaitForSecond(string program, int starter)
    {
        var clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < 30_000)
        {
            foreach (var process in Process.GetProcessesByName("cmd"))
            {
                try
                {
                    if (process.Id != starter && string.Equals(process.MainModule?.FileName, program, StringComparison.OrdinalIgnoreCase))
                    {
                        return process;
                    }
                }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
                {
                    // Ended meanwhile, or not the user's to read: not the test's.
                }

                process.Dispose();
            }

            Thread.Sleep(100);
        }

        return null;
    }
}
