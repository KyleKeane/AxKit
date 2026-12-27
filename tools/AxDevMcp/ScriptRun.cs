using System.Diagnostics;
using System.Text;

namespace AxDevMcp;

/// <summary>What a script's run gave: its exit code and the lines of its standard output and standard error.</summary>
public sealed record ScriptResult(int ExitCode, IReadOnlyList<string> Output, IReadOnlyList<string> Errors);

/// <summary>
/// A script of the repository run as a tool's call runs it (docs/axKit/dev-mcp.md DM-4.1): Windows' own PowerShell by
/// its full path, the script by -File, the words as an argument list, never a command string; waited for to its end.
/// </summary>
public static class ScriptRun
{
    /// <summary>Windows PowerShell 5.1 under the system folder, never one found on the PATH.</summary>
    public static string PowerShell { get; } = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");

    /// <summary>Runs <paramref name="script"/> (a full path) in <paramref name="folder"/> with <paramref name="words"/>, and waits for its end.</summary>
    public static ScriptResult Run(string folder, string script, IReadOnlyList<string> words) =>
        // Outside call, program, Windows PowerShell: a script of the repository the tool names, run in the server's working folder.
        RunProgram(PowerShell, folder, ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", script, .. words]);

    /// <summary>
    /// git in <paramref name="folder"/> with <paramref name="words"/>, found on the PATH as the scripts find it, for the
    /// one question DM-4.5 asks (whether the scripts differ from the commit the worktree stands on).
    /// </summary>
    public static ScriptResult Git(string folder, IReadOnlyList<string> words)
    {
        if (GitPath is not { } git || Inside(git, folder))
        {
            return new ScriptResult(-1, [], [$"git.exe is not found on the PATH outside {folder} (docs/axKit/dev-mcp.md DM-4.5)."]);
        }

        // Outside call, program, git: the status of a few paths of the server's own worktree, read only.
        return RunProgram(git, folder, words);
    }

    /// <summary>git.exe by its full path, found on the PATH once at the start, leaving out the working folder (DM-4.5); null when none.</summary>
    public static string? GitPath { get; } = FindGit(Environment.GetEnvironmentVariable("PATH") ?? "", Environment.CurrentDirectory);

    /// <summary>
    /// The first git.exe in a folder of <paramref name="pathVariable"/> that is a full path and is not
    /// <paramref name="workingFolder"/> or inside it; null when there is none.
    /// </summary>
    public static string? FindGit(string pathVariable, string workingFolder)
    {
        foreach (var entry in pathVariable.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var folder = entry.Trim('"');
            if (!Path.IsPathFullyQualified(folder))
            {
                continue;
            }

            var candidate = Path.Combine(Path.GetFullPath(folder), "git.exe");
            if (!Inside(candidate, workingFolder) && File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Whether <paramref name="path"/> is inside <paramref name="folder"/>.</summary>
    private static bool Inside(string path, string folder)
    {
        var top = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(top, StringComparison.OrdinalIgnoreCase);
    }

    private static ScriptResult RunProgram(string program, string folder, IReadOnlyList<string> words)
    {
        var start = new ProcessStartInfo(program)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = folder,
            StandardOutputEncoding = new UTF8Encoding(false),
            StandardErrorEncoding = new UTF8Encoding(false),
        };
        foreach (var word in words)
        {
            start.ArgumentList.Add(word);
        }

        var output = new List<string>();
        var errors = new List<string>();
        using var outputEnded = new ManualResetEventSlim();
        using var errorsEnded = new ManualResetEventSlim();
        // Outside call, program, the program named (Windows PowerShell or git, above): started in the server's working folder.
        using var process = Process.Start(start) ?? throw new InvalidOperationException($"{program} did not start.");
        process.OutputDataReceived += (_, line) => Add(output, line.Data, outputEnded);
        process.ErrorDataReceived += (_, line) => Add(errors, line.Data, errorsEnded);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        // A script reads no input from a tool's call: its standard input is closed at once, so that a question it asks ends it.
        process.StandardInput.Close();
        // Waited for in finite steps: an infinite wait waits for the pipes' end as well, and a program the script started
        // and left running (a build server) can keep a pipe open after the script ended. What came by then is the
        // answer, and the wait for the pipes' end after the script's is short.
        while (!process.WaitForExit(1000))
        {
        }

        outputEnded.Wait(TimeSpan.FromSeconds(5));
        errorsEnded.Wait(TimeSpan.FromSeconds(5));
        lock (output)
        {
            lock (errors)
            {
                return new ScriptResult(process.ExitCode, [.. output], [.. errors]);
            }
        }
    }

    private static void Add(List<string> lines, string? line, ManualResetEventSlim ended)
    {
        if (line is null)
        {
            ended.Set();
            return;
        }

        lock (lines)
        {
            lines.Add(line);
        }
    }
}
