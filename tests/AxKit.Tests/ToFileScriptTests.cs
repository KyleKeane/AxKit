using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// A long output kept in a file in place of <c>*&gt;</c> (<c>tools/to-file.ps1</c>), run by Windows PowerShell: every
/// stream of a script, its named options handed on as written, goes into the file as UTF-8 without a byte order mark,
/// redacted, with "exit N" as its last line; the console gets one line and the script ends with the command's exit code.
/// A program's error output and its exit code are kept the same way.
/// </summary>
[Trait("Speed", "Slow")]
[Trait("Holds", "shared-tool")]
public sealed class ToFileScriptTests
{
    private static ProcessResult Run(params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "to-file.ps1") }.Concat(arguments))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "to-file.ps1 did not end");
        return result;
    }

    [Fact]
    public void A_scripts_streams_and_options_reach_the_file_as_utf8_with_its_exit_code_last()
    {
        using var temp = new TempFolder("to-file-script");
        var script = temp.File("inner.ps1", "param([string]$Subject = '', [switch]$All)\nWrite-Output \"Subject=[$Subject] All=[$All]\"\nWrite-Error 'an error line'\nWrite-Host 'a host line'\nWrite-Output $env:USERPROFILE\nexit 3\n");
        var output = Path.Combine(temp.Path, "out", "run.txt");

        var result = Run(output, script, "-Subject", "a b", "-All");

        Assert.Equal(3, result.ExitCode);
        Assert.Contains(": 5 lines, the last one exit 3.", result.Printed, StringComparison.Ordinal);
        var bytes = File.ReadAllBytes(output);
        Assert.NotEqual(0xEF, bytes[0]);
        Assert.NotEqual(0xFF, bytes[0]);
        var lines = System.Text.Encoding.UTF8.GetString(bytes).ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        Assert.Equal(["Subject=[a b] All=[True]", "an error line", "a host line", "%USERPROFILE%", "exit 3"], lines);
    }

    [Fact]
    public void A_programs_error_output_and_exit_code_are_kept_and_a_call_without_a_command_is_refused()
    {
        using var temp = new TempFolder("to-file-script");
        var output = Path.Combine(temp.Path, "git.txt");

        var result = Run(output, "git", "-C", temp.Path, "rev-parse", "--verify", "no-such-thing");

        Assert.NotEqual(0, result.ExitCode);
        var lines = File.ReadAllText(output).ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        Assert.Equal($"exit {result.ExitCode}", lines[^1]);
        Assert.True(lines.Length >= 2, string.Join("\n", lines));

        Assert.Equal(2, Run(output).ExitCode);
    }
}
