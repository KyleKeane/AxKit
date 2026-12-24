namespace AxPass.Core;

/// <summary>
/// The window's locks, pure (docs/axPass/SPEC.md PW-4.3, PW-5.4): what an unlock whose answer came too late may say,
/// which of Windows' events lock the database, whether the idle minutes are over, and how long a copied password stays
/// on the clipboard. The window counts the unlocks asked for and the locks (Ctrl+L and Windows' own); an unlock whose
/// answer is dropped says "the window was locked while KeePassXC's tool was answering" only when a lock came since it
/// was asked and no later unlock was asked. Otherwise a second Unlock pressed while the tool was slow would drop the
/// first answer, which would then say the window had been locked though it had not, and its notice would stay over the
/// database the second unlock opened. Tested.
/// </summary>
public static class PassLocks
{
    /// <summary>Whether a dropped unlock says it was dropped by a lock: the locks moved since it was asked (<paramref name="locksThen"/> to <paramref name="locksNow"/>), and it is still the last unlock asked for.</summary>
    public static bool DroppedByLock(int askedThen, int askedNow, int locksThen, int locksNow) =>
        locksThen != locksNow && askedThen == askedNow;

    /// <summary>
    /// The reason the log gives when a switch of Windows' session locks the database (security rule SR-89): the
    /// switches that close a sensitive window's door to axKit Tools, <see cref="AxKit.Core.Mcp.McpRun.SessionSwitchCloses"/>
    /// (Windows locked, the user switched away, a remote connection left, the user signed out), which names them once;
    /// null for the switches back. <paramref name="reason"/> is the name of Windows' <c>SessionSwitchReason</c>, which
    /// this project does not know.
    /// </summary>
    public static string? OfSessionSwitch(string reason) =>
        // Security rule SR-89: axPass locks its database when Windows locks.
        AxKit.Core.Mcp.McpRun.SessionSwitchCloses(reason) is null ? null : "Windows locked";

    /// <summary>The reason the log gives when a change of the computer's power locks the database (security rule SR-89): the computer went to sleep, the change that also closes a sensitive window's door, <see cref="AxKit.Core.Mcp.McpRun.PowerModeCloses"/>, which names it once; null for any other change. <paramref name="mode"/> is the name of Windows' <c>PowerModes</c>.</summary>
    public static string? OfPowerMode(string mode) => AxKit.Core.Mcp.McpRun.PowerModeCloses(mode);

    /// <summary>
    /// Whether the idle minutes the user chose are over (security rule SR-90): no key or mouse move anywhere in Windows
    /// for <paramref name="lockMinutes"/> minutes or more. Never for 0 minutes (Lock after: never), nor while the idle
    /// time is not known (<paramref name="idleMilliseconds"/> below 0).
    /// </summary>
    public static bool IdleOver(long idleMilliseconds, int lockMinutes) =>
        // Security rule SR-90: axPass locks its database after the idle minutes the user chose in Options (Lock after).
        lockMinutes != 0 && idleMilliseconds >= 0 && idleMilliseconds >= (long)lockMinutes * 60_000;

    /// <summary>The seconds a password axPass copies stays on the clipboard (security rule SR-84, PW-5.4): the clipboard's timer and the words that say it.</summary>
    public const int ClipboardSeconds = 30;
}
