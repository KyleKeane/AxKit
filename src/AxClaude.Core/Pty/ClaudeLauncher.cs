using System.Collections;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using AxClaude.Core.Hooks;
using AxKit.Core;

namespace AxClaude.Core.Pty;

/// <summary>Builds the command line and the environment for Claude Code, which <c>AxKit.Core/ClaudeCodeProgram</c> finds (FR-1.2).</summary>
public static class ClaudeLauncher
{
    /// <summary>The native Windows installer, as documented at <see cref="InstallUrl"/>; one source with the Install Claude Code now button (<c>ProgramInstall.ClaudeCode</c>).</summary>
    public static string InstallCommand => ProgramInstall.ClaudeCode.PowerShellCommand!;

    public static string InstallUrl => ProgramInstall.ClaudeCode.Page;

    /// <summary>
    /// How Claude Code is started with these arguments (FR-1.2): <c>claude.exe</c> as it is; npm's <c>claude.cmd</c>
    /// through cmd.exe, every argument quoted, or, when its path or an argument holds a character cmd.exe acts on
    /// inside quotes too, the refusal with <see cref="ClaudeCodeProgram.BatchAdvice"/> after it and nothing to run.
    /// The rule is the bundle's, <c>ClaudeCodeProgram.LineFor</c> over <c>SystemPrograms.LineFor</c>
    /// (docs/axKit/repairs.json R-24).
    /// </summary>
    public static ProgramLine BuildCommandLine(string claudePath, IEnumerable<string> arguments) =>
        ClaudeCodeProgram.LineFor(claudePath, arguments);

    /// <summary>
    /// What <c>claude --version</c> prints, its first line (<c>2.0.30 (Claude Code)</c>), or null when Claude cannot
    /// be started or has not answered within <paramref name="timeout"/>, in which case it is ended with whatever it
    /// started. Asked once per run of the app, logged and named by Copy diagnostics (FR-13.2, FR-13.3), so that a
    /// transcript bug can be matched to the Claude Code that drew the screens (docs/axKit/longevity.md 3.10). A
    /// <c>.cmd</c> runs through cmd.exe, as the session does (<see cref="BuildCommandLine"/>), and one whose path
    /// cmd.exe would act on is not run and gives null.
    /// </summary>
    public static async Task<string?> VersionAsync(string claudePath, TimeSpan timeout)
    {
        var line = BuildCommandLine(claudePath, ["--version"]);
        if (line.Refusal is not null)
        {
            return null;
        }

        var start = new ProcessStartInfo { FileName = line.FileName, Arguments = line.Arguments };
        try
        {
            // The bundle's run (AxKit.Core/ProcessRun, 2026-10-25): both pipes read to their end, so that a full one
            // cannot hold Claude, and a program Claude started that keeps them open is covered by the timeout.
            // Outside call, program, Claude Code: runs the user's Claude Code once with --version, without a window, so
            // that axClaude knows which Claude Code it found and that it runs.
            var result = await ProcessRun.RunAsync(start, [], timeout).ConfigureAwait(false);
            // Ended at the limit before it had finished: what it printed until then is no version.
            if (result.Stopped)
            {
                return null;
            }

            var first = result.Output.Split('\n')[0].Trim();
            return first.Length > 0 ? first : null;
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// Claude Code's question whether it is signed in, <c>auth status</c>: it ends with 0 when Claude Code is signed in
    /// and 1 when it is not (code.claude.com/docs/en/cli-reference; the subcommands checked against the <c>--help</c>
    /// of 2.1.334).
    /// </summary>
    public static readonly IReadOnlyList<string> AuthStatusArguments = ["auth", "status"];

    /// <summary>Claude Code's sign-in through the browser, <c>auth login</c> (<see cref="AuthStatusArguments"/>).</summary>
    public static readonly IReadOnlyList<string> AuthLoginArguments = ["auth", "login"];

    /// <summary>
    /// The folder the sign-in runs in (SM-6.2): the user's home, or a test run's own home. Never a project's folder,
    /// whose own settings Claude Code reads at its start and which can name programs it runs; the sign-in is the
    /// account's, not a project's.
    /// </summary>
    public static string AuthFolder => AutomationEnvironment.Home ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>
    /// Whether Claude Code is signed in (docs/axClaude/stream-mode.md SM-6.2): true for <c>claude auth status</c>'s exit
    /// code 0, false for 1, null when it could not be asked (not started, refused, ended at <paramref name="timeout"/>,
    /// another code). Run in <see cref="AuthFolder"/>, never a project's folder, with the stream's environment. What it
    /// prints names the account: it is never shown, logged or kept, only the exit code is read.
    /// </summary>
    public static async Task<bool?> SignedInAsync(string claudePath, TimeSpan timeout) =>
        await AuthAsync(claudePath, AuthStatusArguments, timeout, CancellationToken.None).ConfigureAwait(false) switch
        {
            0 => true,
            1 => false,
            _ => null,
        };

    /// <summary>
    /// Claude Code's sign-in, <c>claude auth login</c>, which opens the browser (SM-6.2): true when it ended by itself
    /// within <paramref name="timeout"/>, whatever its exit code; false when it was stopped (<paramref name="stop"/>),
    /// ran out of time or could not run. The caller asks <see cref="SignedInAsync"/> after it. Run in
    /// <see cref="AuthFolder"/>, never a project's folder. Nothing it prints is shown, logged or kept.
    /// </summary>
    public static async Task<bool> SignInAsync(string claudePath, TimeSpan timeout, CancellationToken stop) =>
        await AuthAsync(claudePath, AuthLoginArguments, timeout, stop).ConfigureAwait(false) is not null;

    /// <summary>
    /// One <c>claude auth</c> subcommand run to its end without a window, in <see cref="AuthFolder"/> and in a job that
    /// ends it with this process: its exit code, or null when it was not started, was stopped or ran out of time. Its
    /// output is read only so that a full pipe cannot hold it, and dropped.
    /// </summary>
    private static async Task<int?> AuthAsync(string claudePath, IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken stop)
    {
        // Under a test run's guard a program outside the run's folder is refused here (ClaudeCodeProgram.LineFor).
        var line = BuildCommandLine(claudePath, arguments);
        if (line.Refusal is not null)
        {
            return null;
        }

        var start = new ProcessStartInfo { FileName = line.FileName, Arguments = line.Arguments, WorkingDirectory = AuthFolder };
        start.Environment.Clear();
        foreach (var (name, value) in BuildEnvironment())
        {
            start.Environment[name] = value;
        }

        using var job = ChildJob.TryCreate();
        try
        {
            // Outside call, program, Claude Code: runs the user's Claude Code with auth status, to know whether it is
            // signed in, or with auth login, the sign-in the user chose, which opens the browser; only the exit code is used.
            var result = await ProcessRun.RunAsync(start, [], timeout, stop, process => job?.Add(process)).ConfigureAwait(false);
            return result.Stopped ? null : result.ExitCode;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>
    /// The current environment without any CLAUDE* variable (so a nested session is not detected), plus the
    /// variables that make screen reader mode immediate. The hooks' pipe (docs/axClaude/events-and-grounding.md EG-2.8):
    /// a value of <see cref="HookFrame.Variable"/> this process inherited is always taken out, so that a window started
    /// from inside another axClaude's session never reports to that window, and <paramref name="hookPipe"/>, the
    /// variable's value for this start (the pipe's name, <see cref="HookFrame.NewPipeName(string)"/>), is put in when given; a hook's process
    /// inherits it from Claude Code. The same for the pipe of Claude Code's questions when it runs over its stream
    /// (<see cref="Streaming.AskRelay.Variable"/>, docs/axClaude/stream-mode.md SM-7.3): an inherited value is always
    /// taken out, and <paramref name="askPipe"/> is put in when given.
    /// </summary>
    public static Dictionary<string, string> BuildEnvironment(string? hookPipe = null, string? askPipe = null)
    {
        var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            var key = (string)entry.Key;
            if (key.StartsWith("CLAUDE", StringComparison.OrdinalIgnoreCase) && !key.Equals(ClaudeCodeSettings.ConfigDirVariable, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            env[key] = (string?)entry.Value ?? string.Empty;
        }

        env["TERM"] = "xterm-256color";
        env["CLAUDE_AX_STARTUP_QUIET_MS"] = "0";
        env["CLAUDE_AX_PREPARK_MS"] = "0";
        env["CLAUDE_CODE_DISABLE_ALTERNATE_SCREEN"] = "1";
        env.Remove(HookFrame.Variable);
        if (!string.IsNullOrEmpty(hookPipe))
        {
            env[HookFrame.Variable] = hookPipe;
        }

        env.Remove(Streaming.AskRelay.Variable);
        if (!string.IsNullOrEmpty(askPipe))
        {
            env[Streaming.AskRelay.Variable] = askPipe;
        }

        return env;
    }

    /// <summary>
    /// The arguments in a line the user typed (the New session notice, FR-8.6), split the way Windows splits a command
    /// line (CommandLineToArgvW): at whitespace; a double-quoted part keeps its spaces; a backslash is literal except in
    /// front of a quote, where each pair is one backslash and an odd one left over makes the quote literal. So
    /// <c>"C:\Dir With Space\\"</c> is that folder with its trailing backslash. The inverse of <see cref="JoinArguments"/>.
    /// </summary>
    public static IReadOnlyList<string> SplitArguments(string text)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        var hasToken = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\\')
            {
                var run = 1;
                while (i + run < text.Length && text[i + run] == '\\')
                {
                    run++;
                }

                if (i + run < text.Length && text[i + run] == '"')
                {
                    current.Append('\\', run / 2);
                    if (run % 2 == 1)
                    {
                        current.Append('"');
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }

                    i += run;
                }
                else
                {
                    current.Append('\\', run);
                    i += run - 1;
                }

                hasToken = true;
            }
            else if (c == '"')
            {
                // "" is an empty argument; a quoted part joins what is around it: a"b c"d is one argument.
                inQuotes = !inQuotes;
                hasToken = true;
            }
            else if (!inQuotes && char.IsWhiteSpace(c))
            {
                if (hasToken)
                {
                    result.Add(current.ToString());
                    current.Clear();
                    hasToken = false;
                }
            }
            else
            {
                current.Append(c);
                hasToken = true;
            }
        }

        if (hasToken)
        {
            result.Add(current.ToString());
        }

        return result;
    }

    /// <summary>The arguments as one line, quoted where needed, so that <see cref="SplitArguments"/> and Windows give them back.</summary>
    public static string JoinArguments(IEnumerable<string> arguments) => string.Join(' ', arguments.Select(SystemPrograms.QuoteArgument));
}
