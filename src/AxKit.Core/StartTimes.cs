using System.Diagnostics;

namespace AxKit.Core;

/// <summary>The stages of a start (docs/axKit/SPEC.md AX-1.7b), in the order a start that shows a window passes them; a closed list.</summary>
public enum StartStage
{
    /// <summary>The first line of the program's <c>Main</c>: everything before it is Windows and the .NET runtime.</summary>
    Main,

    /// <summary>The program's own preparation done (a test run's variables, the old folders, the app keys, WinForms' configuration), before the app is chosen.</summary>
    Prepared,

    /// <summary>The first line of <c>AppHost.Run</c>: the app's assembly loaded and its <c>Run</c> called.</summary>
    Host,

    /// <summary>The start line written in the app's log.</summary>
    Logged,

    /// <summary>The sound of the window opening handed over (or not due), just before the app makes its window.</summary>
    Opening,

    /// <summary>
    /// A background app's own system-wide key registered (docs/axStart/SPEC.md AS-1.1): right after its settings are
    /// read, before its window is made, the moment from which a press of the key is answered; a dash for every other app.
    /// </summary>
    Key,

    /// <summary>The app's window made: its settings read and its form constructed.</summary>
    Made,

    /// <summary>The window's Load event: its handle and its controls' handles made, before it is visible.</summary>
    Loaded,

    /// <summary>The window's Shown event: visible for the first time.</summary>
    Shown,

    /// <summary>The message loop idle for the first time: everything queued at the start handled.</summary>
    Idle,
}

/// <summary>
/// Where the time of a start goes (docs/axKit/SPEC.md AX-1.7b): a mark per <see cref="StartStage"/>, one read of the
/// stopwatch each, kept in memory; at the first idle the window base writes one line in the log, the milliseconds
/// since the process started at each stage. Nothing here does I/O; the line holds numbers and the stages' names alone
/// (rule 6). <c>tools/start-time.ps1</c> reads the line.
/// </summary>
public static class StartTimes
{
    /// <summary>The words the line starts with; the tool finds the line by them.</summary>
    public const string Opening = "Start times in ms after the process started:";

    // The last stage's number and one: no enumeration of the list before the window is idle.
    private static readonly long[] Stamps = new long[(int)StartStage.Idle + 1];
    private static DateTime _mainUtc;

    /// <summary>Marks the stage now, the first time only: a later mark of the same stage changes nothing.</summary>
    public static void Mark(StartStage stage)
    {
        if (Stamps[(int)stage] != 0)
        {
            return;
        }

        Stamps[(int)stage] = Stopwatch.GetTimestamp();
        if (stage == StartStage.Main)
        {
            _mainUtc = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// The milliseconds after the process started at each stage, in the list's order, null for a stage not marked;
    /// all null when <see cref="StartStage.Main"/> was not marked (no clock to tie the marks to).
    /// </summary>
    public static double?[] Since(DateTime processStartUtc)
    {
        var mainStamp = Stamps[(int)StartStage.Main];
        return mainStamp == 0
            ? new double?[Stamps.Length]
            : Offsets(Stamps, mainStamp, (_mainUtc - processStartUtc).TotalMilliseconds, Stopwatch.Frequency);
    }

    /// <summary>The offsets of the stamps from the process's start, given the stamp at <c>Main</c> and how long after the start <c>Main</c> came; a stamp of 0 is a stage not marked.</summary>
    public static double?[] Offsets(IReadOnlyList<long> stamps, long mainStamp, double mainMs, long frequency) =>
        stamps.Select(stamp => stamp == 0 ? (double?)null : mainMs + (stamp - mainStamp) * 1000.0 / frequency).ToArray();

    /// <summary>
    /// The log's line: "Start times in ms after the process started: main 812, prepared 845, ..., key 1010, ..., idle 1340", every
    /// stage of the list in order, a stage not reached as a dash, each number whole; then, when given, what the
    /// just-in-time compiler took until the idle ("; jit 410 ms, 5230 methods") and how many assemblies were loaded
    /// ("; assemblies 61"), the measure of what compiling ahead of time and loading fewer files would save.
    /// </summary>
    public static string Line(IReadOnlyList<double?> milliseconds, double? jitMs = null, long? jitMethods = null, int? assemblies = null)
    {
        var stages = Enum.GetValues<StartStage>();
        var parts = stages.Select((stage, at) =>
            stage.ToString().ToLowerInvariant() + " " + (at < milliseconds.Count && milliseconds[at] is { } ms ? Whole(ms) : "-"));
        var line = Opening + " " + string.Join(", ", parts);
        if (jitMs is { } jit && jitMethods is { } methods)
        {
            line += $"; jit {Whole(jit)} ms, {methods.ToString(System.Globalization.CultureInfo.InvariantCulture)} methods";
        }

        if (assemblies is { } count)
        {
            line += $"; assemblies {count.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        }

        return line;
    }

    private static string Whole(double ms) => Math.Round(ms).ToString("0", System.Globalization.CultureInfo.InvariantCulture);
}
