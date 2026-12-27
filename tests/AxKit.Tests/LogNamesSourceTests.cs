using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The sources hold every program's name a log line takes to <see cref="LogNames"/> (SPEC AX-5.1a): a process's
/// <c>ProcessName</c> or <c>MainModule.FileName</c> inside a call of <c>Log.Info</c> or <c>Log.Error</c> goes through it.
/// </summary>
[Trait("Holds", "privacy")]
public sealed class LogNamesSourceTests
{
    [Fact]
    public void No_log_call_writes_a_process_name_or_its_program_file_but_through_LogNames()
    {
        var problems = new List<string>();
        var root = SourceTexts.RepositoryRoot();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            problems.AddRange(UnredactedProgramNames(File.ReadAllLines(file)).Select(line => $"{Path.GetRelativePath(root, file)}:{line}"));
        }

        Assert.True(problems.Count == 0, "A log call names a process's program without LogNames.Program (SPEC AX-5.1a): " + string.Join("; ", problems));
    }

    [Fact]
    public void The_log_of_axKit_Tools_names_its_program_and_paths_only_through_LogNames()
    {
        var source = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "src", "AxKit.Core", "Mcp", "McpAudit.cs"));

        Assert.Contains("LogNames.Program(program, detailed)", source, StringComparison.Ordinal);
        Assert.Contains("LogNames.WithoutPaths(client, detailed)", source, StringComparison.Ordinal);
        Assert.Contains("LogNames.WithoutPaths(result, detailed)", source, StringComparison.Ordinal);
        Assert.Contains("LogNames.Detailed", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Line(DateTime.Now, client, program, tool, arguments, result))", source, StringComparison.Ordinal);
    }

    [Fact]
    public void A_log_call_that_names_a_process_name_is_found_over_several_lines_and_one_through_LogNames_is_not()
    {
        string[] planted =
        [
            "Log.Info($\"Ended {process.ProcessName}\");",
            "Log.Info($\"Ended {LogNames.Program(process.ProcessName)}\");",
            "AxKit.Core.Log.Error(\"Started \"",
            "    + Process.GetCurrentProcess().MainModule.FileName);",
            "var name = process.ProcessName;",
        ];
        Assert.Equal([1, 3], UnredactedProgramNames(planted));
    }

    /// <summary>The line numbers of the log calls, each read to its semicolon, that name ProcessName or MainModule.FileName without LogNames.</summary>
    private static List<int> UnredactedProgramNames(IReadOnlyList<string> lines)
    {
        var found = new List<int>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(lines[i], @"\bLog\.(Info|Error)\("))
            {
                continue;
            }

            var call = lines[i];
            for (var next = i + 1; !call.TrimEnd().EndsWith(';') && next < lines.Count && next < i + 20; next++)
            {
                call += lines[next];
            }

            if ((call.Contains(".ProcessName", StringComparison.Ordinal) || call.Contains("MainModule.FileName", StringComparison.Ordinal))
                && !call.Contains("LogNames.", StringComparison.Ordinal))
            {
                found.Add(i + 1);
            }
        }

        return found;
    }
}
