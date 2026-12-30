namespace AxAutomate.Core;

/// <summary>
/// A script that failed in a run of several, played once more alone after the run's last script, and what the run then
/// says of it (docs/axKit/automation.md, "A failed script played again alone"). On 2026-12-21 four scripts failed
/// twice each at one step while ten agents worked on the computer, a shared window was suspected for an hour, and all
/// four passed in the evening's run: it was the computer's load. The second playing tells the two apart; it never
/// changes the run's verdict: the script counts as failed, the exit code is the same, and the record keeps the failure.
/// Once, never more, and no time or count to tune. Not with NVDA (a pass with NVDA is the user's time away from the
/// keyboard, and its failures are read from its own report), not for a run of one script (nothing to tell apart), and
/// not under <see cref="Option"/>. Every line starts with <see cref="Prefix"/>, which tools\run-scripts.ps1 prints.
/// </summary>
public static class PlayedAgain
{
    /// <summary>The command line's option that turns the second playing off (tools\run-scripts.ps1 -NoReplay).</summary>
    public const string Option = "--no-replay";

    /// <summary>The start of every line this class makes.</summary>
    public const string Prefix = "Again alone";

    /// <summary>The longest step or problem a line quotes; a longer one is cut and ends in "...".</summary>
    public const int Longest = 160;

    /// <summary>
    /// Whether the run plays its failed scripts again: some failed, the run had more than one script, it is not a pass
    /// with NVDA, it was not stopped, and the option was not given.
    /// </summary>
    public static bool Plays(int scripts, int failed, bool nvda, bool stopped, bool off) =>
        failed > 0 && scripts > 1 && !nvda && !stopped && !off;

    /// <summary>The line said before the second playing: how many, and that each plays once with nothing else of the run going.</summary>
    public static string Starting(int failed) =>
        $"{Prefix}: the {failed} failed script(s), each played once more with nothing else of the run going.";

    /// <summary>
    /// Where a script failed, in the words of a line: "line 121, expect said Saved" for a step, "after the steps, ..."
    /// for what failed after them (a window that ended by itself, an ERROR in a log), and "outside its steps" when the
    /// result names neither (a workflow that could not run).
    /// </summary>
    public static string Where(ScriptResult result)
    {
        if (result.Failed is { } failed)
        {
            return $"line {failed.Line.Number}, {Cut(failed.Line.Text)}";
        }

        return result.Problems.Count > 0 ? $"after the steps, {Cut(result.Problems[0])}" : "outside its steps";
    }

    /// <summary>
    /// The line for a script that failed again alone: a fault of the script or the program. Where it failed the second
    /// time, and, when that is another place than the first, the first place too.
    /// </summary>
    public static string FailedAgain(string name, string first, string second) =>
        $"{Prefix}, failed again: {name} at {second}{(first == second ? string.Empty : $" (in the run at {first})")}: a fault of the script or the program, to find before the push.";

    /// <summary>The line for a script that passed alone: the run or the computer's load; it is played again by its file.</summary>
    public static string PassedAlone(string name, string file) =>
        $"{Prefix}, passed: {name}: failed under the run or the computer's load; play it again by its file, {file}.";

    /// <summary>The last line: the two counts.</summary>
    public static string Counts(int failedAgain, int passedAlone) =>
        $"{Prefix}: {failedAgain} failed again, {passedAlone} passed alone.";

    /// <summary>
    /// A script's file as a line names it: from the repository's top when it is under it ("tests\scripts\axTask\33-x.txt"),
    /// otherwise as given.
    /// </summary>
    public static string FileOf(string script, string? repository)
    {
        var full = Path.GetFullPath(script);
        if (repository is null)
        {
            return full;
        }

        var relative = Path.GetRelativePath(repository, full);
        return relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative) ? full : relative;
    }

    private static string Cut(string text)
    {
        var one = text.ReplaceLineEndings(" ").Trim();
        return one.Length > Longest ? one[..Longest] + " ..." : one;
    }
}
