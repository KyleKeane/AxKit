namespace AxTerminal.Core;

/// <summary>
/// What axTerminal's window says of the shell, made from plain values: the word of a command's end and the sentence
/// it is said in (SPEC.md AT-5.1), the state in the status bar (AT-2.3) and F7's sentence (AT-2.3, AT-D8). The window
/// reads the model and the settings and hands the values over; the words are written here alone.
/// </summary>
public static class TerminalWords
{
    /// <summary>The first prompt of a run: said after the shell's banner.</summary>
    public const string Ready = "Ready";

    /// <summary>A command ended with no exit code or 0.</summary>
    public const string Done = "Done";

    /// <summary>A command ended with an error; alone for an error of PowerShell's own (<see cref="ShellTexts.ErrorWithoutCode"/>), with the code otherwise.</summary>
    public const string Failed = "Failed";

    /// <summary>The state and F7 while the shell's process has ended.</summary>
    public const string ShellEnded = "Shell ended";

    /// <summary>The state and F7 between the shell's start and its first prompt.</summary>
    public const string Starting = "Starting";

    /// <summary>The state while the shell waits at its prompt.</summary>
    public const string Idle = "Idle";

    /// <summary>F7 while the shell gives no integration marks (a custom shell), so that nothing is known of a command.</summary>
    public const string NoMarks = "No marks from this shell";

    /// <summary>The word of a command's end from its exit code: "Done", "Failed", or "Failed, exit code 3".</summary>
    public static string Finished(int? code) =>
        code is null or 0 ? Done : code == ShellTexts.ErrorWithoutCode ? Failed : $"{Failed}, exit code {code}";

    /// <summary>
    /// The word that waited and the output held with it, as one announcement (AT-5.1): the word of a command's end
    /// first, "Done. hello"; "Ready" after the banner it ends, "banner. Ready", the banner's own full stop not doubled.
    /// With <paramref name="announceDone"/> off "Done" is not said and the output goes alone; "Failed" is always said.
    /// Null when nothing is to be said.
    /// </summary>
    public static string? WithFinished(string? word, string? speech, bool announceDone)
    {
        var said = word == Done && !announceDone ? null : word;
        return speech is null ? said
            : said is null ? speech
            : said == Ready ? $"{speech.TrimEnd('.', ' ')}. {said}"
            : $"{said}. {speech}";
    }

    /// <summary>
    /// The state in the status bar (AT-2.3): "Shell ended", nothing while the shell gives no marks (AT-1.4), "Running:"
    /// with the command, "Starting" before the first prompt, then "Idle".
    /// </summary>
    public static string State(bool shellRunning, bool hasMarks, bool running, string? runningCommand, bool hasPrompt) =>
        !shellRunning ? ShellEnded
        : !hasMarks ? string.Empty
        : running ? $"Running: {runningCommand}"
        : !hasPrompt ? Starting
        : Idle;

    /// <summary>
    /// F7 (AT-2.3, AT-D8): the state, with the running command and its whole seconds since <paramref name="runningSince"/>
    /// (0 when unknown), or the shell's name while idle; then the prompt, or the directory while there is none.
    /// </summary>
    public static string WhatIsRunning(bool shellRunning, bool hasMarks, bool running, string? runningCommand, DateTime? runningSince, DateTime now,
        string? prompt, string shellName, string directory)
    {
        var seconds = runningSince is { } since ? (int)(now - since).TotalSeconds : 0;
        var text = !shellRunning ? ShellEnded
            : running ? $"Running: {runningCommand}, {seconds} seconds"
            : !hasMarks ? NoMarks
            : prompt is null ? Starting
            : $"{Idle}, {shellName}";
        return prompt is { } shown ? $"{text}, {shown}" : $"{text}, {directory}";
    }
}
