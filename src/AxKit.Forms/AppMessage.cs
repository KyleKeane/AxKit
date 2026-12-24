using System.Runtime.InteropServices;
using System.Text;
using AxKit.Core;
using static AxKit.Forms.User32;

namespace AxKit.Forms;

/// <summary>
/// What one process hands another's window (docs/axMedia/SPEC.md AM-1.3): a verb and the paths it is about, and
/// whether the start that hands them is a window a run through axKit Tools started (<see cref="ForTool"/>,
/// <see cref="ToolDoor.StartedForTool"/>): its paths were not named by the user's own hands, and the window that takes
/// them remembers none of them (docs/axKit/mcp.md MC-7.0).
/// </summary>
public sealed record HandOver(string Verb, IReadOnlyList<string> Paths, bool ForTool = false);

/// <summary>
/// The hand-over between a starting process and the open window of the same app (docs/axMedia/SPEC.md AM-1.2,
/// AM-1.3, AM-D4; docs/axPreview/SPEC.md AP-1.2): an app that keeps one window (axMedia, axPreview) is started with
/// paths, finds its newest open window through the same window list the Window menu reads, hands the paths over with
/// one <c>WM_COPYDATA</c> message carrying a text (the verb, then one path per line), and ends. For the verbs that
/// take the focus it first lets the window's process bring itself to the front (<c>AllowSetForegroundWindow</c>,
/// which this process may grant because the user's own command started it), so that the window activates itself
/// once the paths are applied and NVDA reads the new content, not the old. The window reads the message in its
/// <c>WndProc</c> through <see cref="Receive"/>. Win32 of the plainest kind: synchronous, one-way, nothing on the
/// network (G6). The text form is pure and tested in <c>tests/AxKit.Tests</c>; the sending and receiving are checked
/// with the apps.
/// </summary>
public static class AppMessage
{
    /// <summary>axMedia: the queue replaced by the paths (a file with its folder's media files after it, a folder's media files) and played.</summary>
    public const string Play = "play";

    /// <summary>axMedia: the paths appended to the queue; nothing starts, and the focus stays where it was.</summary>
    public const string Add = "add";

    /// <summary>axPreview: the one file shown.</summary>
    public const string Open = "open";

    /// <summary>axStart: the hidden window shown with the focus in its field (docs/axStart/SPEC.md AS-1.2); no paths.</summary>
    public const string Show = "show";

    /// <summary>axChatCloud: the one line after the verb put into the message field, not sent, and the window in front (axHelp's conversation, docs/axHelp/SPEC.md HE-2).</summary>
    public const string Message = "message";

    /// <summary>
    /// axChatCloud: the one line after the verb, the text selected in another program, put into the message field on a
    /// line of its own and selected whole, so that typing replaces it, not sent, and the window in front (axHelp's
    /// conversation's hotkey, the bundle's launch sequence, docs/axHelp/SPEC.md HE-2.10). Never a command line: a start's
    /// command line is visible to every program of the account.
    /// </summary>
    public const string Selection = "selection";

    /// <summary>axChatCloud's window that hides on closing: closed for good, Claude ended, without a question (axHelp's Quit ends its conversation, docs/axHelp/SPEC.md HE-1.3); no paths, and the window does not come to the front.</summary>
    public const string End = "end";

    /// <summary>
    /// Any axKit window: the one line after the verb said, as the window's own announcement, and nothing else; the
    /// window does not come to the front (docs/axKit/mcp.md MC-7.5a: a change run through axKit Tools in a window behind,
    /// said in the axKit window in front).
    /// </summary>
    public const string Said = "said";

    /// <summary>
    /// Any axKit window: its title set again from its own door of axKit Tools (docs/axKit/SPEC.md AX-9.6), sent by the
    /// window where a switch was turned to every other open window of the bundle; no paths, nothing said, and the window
    /// does not come to the front. Any program can send it and nothing follows for the title: the message carries
    /// nothing, and the window reads its door itself, from the file or its own memory, as it does when it is activated;
    /// what each one costs is that read on the window's thread, so a flood of them slows the window as a flood of
    /// "said" would. Sent only to a window whose title shows the door's words (<see cref="BundleWindows.ShowsDoor"/>):
    /// a window of a version before them knows no "door", and axMedia's took every verb as a play.
    /// </summary>
    public const string Door = "door";

    private const int WM_COPYDATA = 0x004A;
    private const uint SMTO_NORMAL = 0x0000;
    private const uint SMTO_ABORTIFHUNG = 0x0002;
    private const uint TimeoutMs = 5000;

    /// <summary>Marks a message as the bundle's, so that another program's WM_COPYDATA is left alone: the letters AXKIT.</summary>
    private static readonly nint Signature = unchecked((nint)0x41584B4954L);

    /// <summary>Whether a verb brings the window to the front (the window does it itself, once the paths are applied): everything but an add, which leaves the user where they are (AM-D3), a said and a door, which change nothing of where the user is. An end does: a window with something to lose comes up to ask before it closes (axChatCloud FR-9.6).</summary>
    public static bool TakesFocus(string verb) =>
        !string.Equals(verb, Add, StringComparison.Ordinal) && !string.Equals(verb, Said, StringComparison.Ordinal) && !string.Equals(verb, Door, StringComparison.Ordinal);

    /// <summary>
    /// Why a hand-over is refused by the window it reached, null when it is taken:
    /// the sender names a window of its own in the message's wParam, and a window of a test run takes the message
    /// only when that window belongs to a process of the run, the comparison the sender makes of its target
    /// (<see cref="BundleWindows.Reachable(nint)"/>). It keeps a run and the user's own windows apart and guards
    /// nothing else: which program file sent it is not asked (the maintainer's decision of 2026-12-02, bundle
    /// AX-11.13), a "message" is said aloud and an "end" asks before anything is lost.
    /// </summary>
    public static string? SenderRefusal(bool namesWindow, bool windowInReach) =>
        !namesWindow ? "the hand-over names no sending window"
        : !windowInReach ? "the hand-over's sending window is not of this test run"
        : null;

    /// <summary>The word after the verb, on its line, of a message from a window a run through axKit Tools started (<see cref="HandOver.ForTool"/>).</summary>
    public const string ForToolMark = "for-tool";

    /// <summary>
    /// Whether a verb hands over a place the window that takes it may remember (axMedia's play and add, axPreview's
    /// open): the verbs that carry <see cref="ForToolMark"/>. The other verbs never carry it, so that a window of an
    /// earlier version, which knows no mark, never reads one as a part of their line; for play, add and open such a window
    /// that is still open after an update reads the mark as a part of what it is handed.
    /// </summary>
    public static bool CarriesPlace(string verb) =>
        string.Equals(verb, Play, StringComparison.Ordinal) || string.Equals(verb, Add, StringComparison.Ordinal) || string.Equals(verb, Open, StringComparison.Ordinal);

    /// <summary>The text of a message: the verb on the first line, with <see cref="ForToolMark"/> after it when <paramref name="forTool"/> and the verb hands over a place (<see cref="CarriesPlace"/>), then one path per line.</summary>
    public static string Format(string verb, IEnumerable<string> paths, bool forTool) =>
        string.Join("\n", [forTool && CarriesPlace(verb) ? verb + " " + ForToolMark : verb, .. paths]);

    /// <summary>The text of a message from a window the user started himself (<see cref="Format(string, IEnumerable{string}, bool)"/>).</summary>
    public static string Format(string verb, IEnumerable<string> paths) => Format(verb, paths, forTool: false);

    /// <summary>The verb, the paths and the mark back from a message's text; null when the text has no verb. A message without the mark (one of an older version too) is not for a tool.</summary>
    public static HandOver? Parse(string text)
    {
        var lines = text.Split('\n').Select(line => line.TrimEnd('\r', '\0')).ToList();
        if (lines.Count == 0 || lines[0].Trim().Length == 0)
        {
            return null;
        }

        var first = lines[0].Trim();
        var forTool = first.EndsWith(" " + ForToolMark, StringComparison.Ordinal);
        var verb = forTool ? first[..^(ForToolMark.Length + 1)].Trim() : first;
        return new HandOver(verb, lines.Skip(1).Where(line => line.Length > 0).ToList(), forTool);
    }

    /// <summary>
    /// Hands the verb and the paths to the newest open window of the app (the first in Z order, as the Window menu
    /// lists them); true when a window took them, so that the starting process can end without a window of its own.
    /// False when the app has no window, or the window did not answer within five seconds.
    /// </summary>
    public static bool Send(string appName, string verb, IReadOnlyList<string> paths)
    {
        var target = NewestWindow(appName, WindowMenu.OpenWindows);
        return target != 0 && SendTo(target, appName, verb, paths);
    }

    /// <summary>
    /// The newest open window of the app among those <paramref name="openWindows"/> lists (<see cref="Send"/> gives it
    /// <see cref="WindowMenu.OpenWindows"/>; a test gives a list of its own and reaches no window); 0 when the name is
    /// no app of the bundle, the list then not asked for, or the app has no window.
    /// </summary>
    public static nint NewestWindow(string appName, Func<IReadOnlyList<AxKitWindow>> openWindows)
    {
        if (Dispatch.ByName(appName) is not { } app)
        {
            return 0;
        }

        var windows = AxKitWindows.Of(openWindows(), app);
        return windows.Count == 0 ? 0 : windows[0].Handle;
    }

    /// <summary>
    /// Hands the verb and the paths to one window found by the caller: axStart's, which is hidden and so not in the
    /// axKit menu's list (docs/axStart/SPEC.md AS-1.2). True when the window took them.
    /// </summary>
    public static bool SendTo(nint target, string appName, string verb, IReadOnlyList<string> paths)
    {
        // In a test run the paths go only to a window of the run, never to the user's own (RunMembership).
        if (!InReach(target))
        {
            NotTaken(verb, $"A window titled as {appName}'s is not of this test run; nothing handed over");
            return false;
        }

        if (TakesFocus(verb))
        {
            // Security rule SR-116: Every right to the foreground axKit hands on goes to one process by its id.
            // The window brings itself to the front once it has applied the paths; this process, started by the
            // user's own command, passes its right to do so on to the window's process.
            GetWindowThreadProcessId(target, out var processId);
            AllowSetForegroundWindow(processId);
        }

        // A message that hands over a place carries this process's mark (Format, CarriesPlace): the paths of a window a
        // run through axKit Tools started are not remembered by the window that takes them (HandOver.ForTool).
        // Security rule SR-29: A window started by a run through axKit Tools judges the paths it was started on again before it opens anything.
        var bytes = Encoding.Unicode.GetBytes(Format(verb, paths, ToolDoor.StartedForTool) + "\0");
        var buffer = Marshal.AllocHGlobal(bytes.Length);
        // The sender's own window for the message's wParam, which the receiver checks (SenderRefusal): a window that
        // takes no messages and shows nothing, made for this one send, since a starting process has no other.
        var sender = new NativeWindow();
        try
        {
            sender.CreateHandle(new CreateParams { Parent = MessageOnly });
            Marshal.Copy(bytes, 0, buffer, bytes.Length);
            var data = new CopyData { Signature = Signature, Length = (uint)bytes.Length, Data = buffer };
            if (SendMessageTimeoutW(target, WM_COPYDATA, sender.Handle, ref data, SMTO_NORMAL | SMTO_ABORTIFHUNG, TimeoutMs, out var result) == 0 || result == 0)
            {
                NotTaken(verb, $"The open {appName} window did not take the {verb} message");
                return false;
            }
        }
        finally
        {
            sender.DestroyHandle();
            Marshal.FreeHGlobal(buffer);
        }

        Log.Info($"Handed {verb} with {paths.Count} path(s) to the open {appName} window");
        return true;
    }

    /// <summary>
    /// A hand-over that was not taken, in the log: an error, but for a "door" (<see cref="Door"/>), which a window that
    /// closed or was busy meanwhile, or a test run's on the user's desktop, does not take as a matter of course; it is
    /// information, since an error fails a window run and stands among the errors a report carries.
    /// </summary>
    private static void NotTaken(string verb, string message)
    {
        if (string.Equals(verb, Door, StringComparison.Ordinal))
        {
            Log.Info(message);
        }
        else
        {
            Log.Error(message);
        }
    }

    /// <summary>
    /// For a window's <c>WndProc</c>: the verb and the paths of a hand-over message, or null for any other message
    /// (another program's WM_COPYDATA included). The window sets <c>m.Result</c> to 1 when it takes them, which is
    /// what <see cref="Send"/> waits for.
    /// </summary>
    public static HandOver? Receive(ref Message m)
    {
        if (m.Msg != WM_COPYDATA || m.LParam == 0)
        {
            return null;
        }

        var data = Marshal.PtrToStructure<CopyData>(m.LParam);
        if (data.Signature != Signature || data.Data == 0 || data.Length < 2)
        {
            return null;
        }

        // The receiving side's check of who sent it (SenderRefusal), for every verb: every sender is SendTo.
        if (SenderRefusal(m.WParam != 0, m.WParam != 0 && InReach(m.WParam)) is { } refusal)
        {
            Log.Info("A hand-over was refused: " + refusal);
            return null;
        }

        return Parse(Marshal.PtrToStringUni(data.Data, (int)(data.Length / 2)) ?? string.Empty);
    }

    /// <summary>HWND_MESSAGE: the parent of a window that only exists to be named.</summary>
    private static readonly nint MessageOnly = -3;

    /// <summary>
    /// Whether a hand-over may go to the window or come from it (<see cref="BundleWindows.Reachable(nint)"/>): a test
    /// run's window neither hands anything to the user's own window nor takes anything from it; outside a run every
    /// window is in reach.
    /// </summary>
    private static bool InReach(nint window) => BundleWindows.Reachable(window);

    /// <summary>
    /// Whether a window of this program answers at all (docs/axKit/SPEC.md AX-1.9): an empty message
    /// it must only return from, given the hand-over's own time. False for a window that hangs, and in a test run
    /// for one that is not the run's. For a start that has nothing to hand over (a background app's start with --hidden).
    /// </summary>
    public static bool Answers(nint target) =>
        InReach(target) && SendMessageTimeoutW(target, WM_NULL, 0, 0, SMTO_NORMAL | SMTO_ABORTIFHUNG, TimeoutMs, out _) != 0;

    private const uint WM_NULL = 0;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint SendMessageTimeoutW(nint hWnd, uint msg, nint wParam, nint lParam, uint flags, uint timeout, out nint result);

    /// <summary>COPYDATASTRUCT: a number of the sender's choosing, the byte count, and the bytes.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct CopyData
    {
        public nint Signature;
        public uint Length;
        public nint Data;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint SendMessageTimeoutW(nint hWnd, uint msg, nint wParam, ref CopyData lParam, uint flags, uint timeout, out nint result);

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(uint processId);
}
