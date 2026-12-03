namespace AxKit.Core;

/// <summary>
/// Whose run the code on this flow is (docs/axKit/mcp.md MC-7, the lock-down of 2026-12-03): the user's own
/// (<see cref="Outside"/>), a run an AI tool asked for through axKit Tools that the user was not asked about
/// (<see cref="Unasked"/>), or one the user allowed with Yes (<see cref="Allowed"/>).
/// </summary>
public enum ToolRunState
{
    Outside,
    Unasked,
    Allowed,
}

/// <summary>
/// One run of a command or a verb for an AI tool (<see cref="ToolScope"/>): its state, the tool's name, and where a
/// door's refusal is said in the window (<see cref="Say"/>, the window's announcement; null where there is no window).
/// Each refusal is said once a run, however many doors refuse it; <see cref="Refusals"/> holds them in order for the
/// tool's answer. Thread safe: a door may refuse on a background task the run started.
/// </summary>
public sealed class ToolRun(ToolRunState state, string client, Action<string>? say)
{
    private readonly List<string> _refusals = [];

    public ToolRunState State { get; } = state;

    public string Client { get; } = client;

    public Action<string>? Say { get; } = say;

    /// <summary>The refusals of this run so far, each once, in the order they came.</summary>
    public IReadOnlyList<string> Refusals
    {
        get
        {
            lock (_refusals)
            {
                return [.. _refusals];
            }
        }
    }

    /// <summary>A door refused: the words are kept and said, the first time only.</summary>
    public void Refused(string words)
    {
        lock (_refusals)
        {
            if (_refusals.Contains(words))
            {
                return;
            }

            _refusals.Add(words);
        }

        Say?.Invoke(words);
    }
}

/// <summary>
/// The run the code on this flow belongs to (docs/axKit/mcp.md MC-7, the lock-down of 2026-12-03), which the doors of
/// <see cref="ToolDoor"/> ask. It flows with the code as .NET's execution context does: through an await, a task, a
/// thread started with <see cref="Thread.Start()"/> and a window's <c>BeginInvoke</c>; a thread started with
/// <c>UnsafeStart</c> begins outside (a console's or a stream's reader, which runs for the user long after the run that
/// started it). Set in one place alone, the window base's <c>InToolRun</c>, through <see cref="Run{T}"/>, which puts the
/// earlier run back when it ends; <c>ToolScopeTests</c> reads the sources to keep it so.
/// </summary>
public static class ToolScope
{
    private static readonly AsyncLocal<ToolRun?> Now = new();

    /// <summary>The run of this flow, null outside every run.</summary>
    public static ToolRun? Current => Now.Value;

    public static ToolRunState State => Now.Value?.State ?? ToolRunState.Outside;

    /// <summary>The work done as the run's, the earlier run (or none) put back after it, whatever it throws.</summary>
    public static T Run<T>(ToolRun run, Func<T> work)
    {
        var before = Now.Value;
        Now.Value = run;
        try
        {
            return work();
        }
        finally
        {
            Now.Value = before;
        }
    }
}
