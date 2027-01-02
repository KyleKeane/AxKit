using System.Diagnostics;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// Runs one of the tracking tools (<c>tools/quiet-keys.ps1</c>, <c>tools/owed.ps1</c>, <c>tools/show.ps1</c>) by Windows
/// PowerShell on a copy of the repository the test made: the script and its helper, and the data files of its own.
/// </summary>
internal static class TrackingScriptRun
{
    /// <summary>A folder holding the tools the scripts need, ready for the test's own data files.</summary>
    public static TempFolder Repository(string prefix, params string[] tools)
    {
        var copy = new TempFolder(prefix);
        // Beside tests/fixtures: no test stands in this file, so it has no rule to name as a reader of the repository has (tools/rules.ps1).
        var source = Path.GetFullPath(Path.Combine(Fixtures.Folder(), "..", "..", "tools"));
        foreach (var tool in tools.Concat(["tracking-lines.ps1"]))
        {
            copy.File("tools/" + tool, File.ReadAllText(Path.Combine(source, tool)));
        }

        return copy;
    }

    public static ProcessResult Run(TempFolder repository, string script, params string[] arguments)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        var first = new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repository.Path, "tools", script) };
        foreach (var argument in first.Concat(arguments).Concat(["-Repository", repository.Path]))
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, $"{script} did not end");
        return result;
    }

    public static string Text(TempFolder repository, string name) =>
        File.ReadAllText(Path.Combine(repository.Path, name.Replace('/', Path.DirectorySeparatorChar)));
}
