namespace AxKit.TestShared;

/// <summary>
/// The one time limit of the tests that start a script, Windows PowerShell or git and wait for it. It is not a measure
/// of speed: it is only the time after which a script or program that never ends fails its test, set far above a slow
/// runner's start of Windows PowerShell (v6.0.0's release run took 1 minute 56 seconds for a test whose limit was 60
/// seconds, with the other test projects running beside it). A limit that is the thing a test proves (a wait that ends,
/// a hold of some milliseconds, a window's own timeout) is not this one. Compiled into every test project through
/// tests/Directory.Build.props; <c>ScriptLimitTests</c> fails when a test file writes 60 or 120 seconds by hand.
/// </summary>
internal static class ScriptLimit
{
    /// <summary>Five minutes for one start of a script, PowerShell or git, passed to <c>ProcessRun.Run</c>.</summary>
    public static readonly TimeSpan ForOneStart = TimeSpan.FromMinutes(5);
}
