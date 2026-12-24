namespace AxAutomate.Core;

/// <summary>
/// How one operation of the runner travels with NVDA listening (<see cref="ScriptLines.WithNvda"/>; the maintainer's
/// ask of 2026-12-16 for an inventory of the NVDA checks that should press real keys, so that what NVDA says and where
/// the focus is are checked as a person meets them): what it sends to the window, and what it reads. Each is one of
/// the closed lists below (<see cref="Sends"/>, <see cref="Reads"/>); docs/axKit/automation.md section 3 prints them
/// in a table that <c>NvdaPathTests</c> holds to these words.
/// </summary>
public sealed record NvdaPath(string Send, string Read)
{
    public const string RealKey = "a real key (SendInput); the next waits until NVDA starts to speak, 400 ms at most";
    public const string RealKeyAtPace = "real keys (SendInput) at the step's own pace, never waiting for NVDA";
    public const string RealKeyHeld = "a real key (SendInput) held down: its key-downs at the step's own pace with no key-up between, its presses while it is down, then one key-up";
    public const string RealText = "real characters (SendInput) 20 ms apart, then a wait until NVDA starts to speak";
    public const string RealTextAndKeys = "real characters and keys, as type and keys send them";
    public const string KeyOrChoose = "the command's real key, as keys sends it; a command with no key through the channel's choose";
    public const string ChannelKeys = "keys posted through the channel all at once, no real key";
    public const string ChannelCommand = "a channel command no key carries";
    public const string WindowMade = "a window started or made current, brought to the front, then a wait for NVDA's reading";
    public const string WindowLeft = "the window left through the channel, no key, then brought to the front again as a window made current is, and a wait for NVDA's reading";
    public const string Mcp = "a request of axKit Tools, the runner its client";
    public const string ThreadHeld = "no key; the window's own thread suspended for a moment during the next step that presses keys";
    public const string Nothing = "nothing to a window";

    public const string WindowRecord = "the window's own record or answer";
    public const string WindowThenNvda = "the window's own record, then NVDA's capture log";
    public const string CaptureLog = "NVDA's capture log";
    public const string McpAnswers = "axKit Tools' answers";
    public const string ProcessEnd = "whether the window's process ended";
    public const string CommandOutput = "the command's exit code and output";
    public const string ReadsNothing = "nothing";

    /// <summary>Every way a step may send, in the order of the table.</summary>
    public static readonly IReadOnlyList<string> Sends = [RealKey, RealKeyAtPace, RealKeyHeld, RealText, RealTextAndKeys, KeyOrChoose, ChannelKeys, ChannelCommand, WindowMade, WindowLeft, Mcp, ThreadHeld, Nothing];

    /// <summary>Every way a step may read.</summary>
    public static readonly IReadOnlyList<string> Reads = [WindowRecord, WindowThenNvda, CaptureLog, McpAnswers, ProcessEnd, CommandOutput, ReadsNothing];
}
