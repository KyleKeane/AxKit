using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Forms;

/// <summary>
/// What the question area (<see cref="ControlArea"/>), the notices (<see cref="OverlayPanel"/>) and the field a
/// question gives the focus back to (<see cref="ConversationForm"/>) share about a key that answers
/// (docs/axKit/SPEC.md AX-6.4), beside the hold itself (<see cref="AxKit.Core.KeyHold"/>): how a repeat is told from
/// a press, what is said once an Enter held in a text is let go, and how a key the hold took is heard.
/// </summary>
internal static class AnswerKeys
{
    /// <summary>Bit 30 of a key message's second parameter: the key was down already, so this message is its repeat.</summary>
    private const long WasDown = 1L << 30;

    /// <summary>A key pressed while Alt is down, or F10: Windows sends it as a system key.</summary>
    private const int WM_SYSKEYDOWN = 0x0104;

    /// <summary>The character a key press typed; a repeat's character carries the same bit as its key message.</summary>
    private const int WM_CHAR = 0x0102;

    /// <summary>The virtual key of Enter, the main keyboard's and the numeric keypad's alike.</summary>
    private const int VK_RETURN = 0x0D;

    /// <summary>A key let go, and with Alt down (or F10) a system key's.</summary>
    private const int WM_KEYUP = 0x0101, WM_SYSKEYUP = 0x0105;

    /// <summary>
    /// Whether a key message is the repeat of a key held down, and no press: Windows sends key-down again and again
    /// while a key stays down, each with the bit that says the key was down before, and the character such a message
    /// types carries the bit too. A repeat of a key that answers never answers a question or a notice, held or not:
    /// the first press answered what the user heard, and a key still down a moment later would answer what came in
    /// its place. With Alt down the message is a system key's, which is read the same way (a button's letter).
    /// In a text, NVDA takes a held Enter, Backspace or Delete and sends each repeat on as a fresh press and release,
    /// without the bit (measured 2026-12-15 and 2026-12-22; notes/gotchas.md): there such a key that comes within a
    /// second, or Windows' repeat delay and a margin when longer (<see cref="HeldKeyRun.WindowMs"/>, 1 s on the maintainer's computer), of
    /// the same key's last key-down or key-up, with no other key or typed character between, is the same key still
    /// held (<see cref="HeldKeyRun"/>), and so is the character it types. A query only: where such a repeat is taken,
    /// the taker tells <see cref="RepeatTaken"/>.
    /// </summary>
    public static bool IsRepeat(in Message message) =>
        message.Msg is User32.WM_KEYDOWN or WM_SYSKEYDOWN or WM_CHAR
        && ((message.LParam.ToInt64() & WasDown) != 0 || HeldInText(message));

    /// <summary>
    /// Whether <paramref name="message"/> is the very message <see cref="Note"/> judged a key still held (its number
    /// among those the thread took, and its window): a key-down that <see cref="HeldKeyRun.Judged"/> takes with the
    /// modifiers down now, or the character it types, and its window a text. NVDA sends on in this way only in a text,
    /// so nothing outside one is judged by time.
    /// </summary>
    private static bool HeldInText(in Message message) =>
        t_heldWindow != 0 && t_heldWindow == message.HWnd && t_heldMessage == MessageCount.Taken
        && (message.Msg == User32.WM_KEYDOWN && JudgedNow((int)(message.WParam.ToInt64() & 0xFFFF))
            || message.Msg == WM_CHAR && HeldKeyRun.Types(t_heldKey, (int)(message.WParam.ToInt64() & 0xFFFF)))
        && Control.FromChildHandle(message.HWnd) is TextBoxBase;

    /// <summary>Whether a key-down of <paramref name="key"/> is judged by its time with the modifiers down now (<see cref="HeldKeyRun.Judged"/>).</summary>
    private static bool JudgedNow(int key)
    {
        var modifiers = Control.ModifierKeys;
        return HeldKeyRun.Judged(key, (modifiers & Keys.Control) != 0, (modifiers & Keys.Alt) != 0);
    }

    /// <summary>
    /// Told where a repeat is taken (<see cref="IsRepeat"/> said true, and the key answers nothing), with no sound.
    /// For an Enter key-down taken as held by its time alone, with no bit 30 (NVDA's re-sent Enter in a text), the run
    /// notes it (<see cref="HeldKeyRun.Taken"/>) and the window that holds the text waits <see cref="HeldKeyRun.AfterMs"/>
    /// from now before it says what the repeats cut off (<see cref="AxKitForm.WaitForHeldEnter"/>): each repeat puts it
    /// off again, so it speaks once the key is let go. Anything else (a marked repeat, the character that follows, a
    /// key in a list, a key other than Enter) changes nothing. Told twice for one message, the same as once.
    /// </summary>
    public static void RepeatTaken(in Message message)
    {
        if (message.Msg != User32.WM_KEYDOWN || (message.LParam.ToInt64() & WasDown) != 0
            || (message.WParam.ToInt64() & 0xFFFF) != VK_RETURN || !HeldInText(message))
        {
            return;
        }

        t_run!.Taken();
        var window = Control.FromChildHandle(message.HWnd)?.FindForm() as AxKitForm;
        if (!ReferenceEquals(window, t_waiting))
        {
            t_waiting?.StopWaitingForHeldEnter();
        }

        t_waiting = window is { IsDisposed: false } ? window : null;
        t_waiting?.WaitForHeldEnter();
    }

    /// <summary>The window whose wait for the end of a held Enter runs (<see cref="RepeatTaken"/>); null while none does.</summary>
    [ThreadStatic]
    private static AxKitForm? t_waiting;

    /// <summary>Whether a repeat of the run was taken and its end is not yet answered for: the tests' view of the run.</summary>
    internal static bool WaitingForHeldEnter => t_run?.Waiting == true;

    /// <summary>
    /// The wait of <paramref name="window"/> is over, the key let go: what it says now (<see cref="HeldKeyRun.Ended"/>),
    /// from when it last gave words to the screen reader and whether a notice shows. Nothing when its wait is no longer
    /// the one that runs.
    /// </summary>
    internal static AfterHeldEnter HeldEnterEnded(AxKitForm window, int? saidAt, bool noticeShows)
    {
        if (!ReferenceEquals(window, t_waiting) || t_run is null)
        {
            return AfterHeldEnter.Nothing;
        }

        t_waiting = null;
        return t_run.Ended(Environment.TickCount, saidAt, noticeShows);
    }

    /// <summary>Another key, or a fresh press: the user has moved on, and the window waiting says nothing for the run.</summary>
    private static void StopWaiting()
    {
        t_waiting?.StopWaitingForHeldEnter();
        t_waiting = null;
    }

    /// <summary>The run of one key on this thread: which key, and when its last key-down or key-up came.</summary>
    [ThreadStatic]
    private static HeldKeyRun? t_run;

    /// <summary>The number (<see cref="MessageCount.Taken"/>) of the message judged a key still held, the key-down or its character.</summary>
    [ThreadStatic]
    private static long t_heldMessage;

    /// <summary>The window that message went to; 0 while no message is so judged.</summary>
    [ThreadStatic]
    private static nint t_heldWindow;

    /// <summary>The virtual key of the key-down judged still held, whose character may follow (<see cref="t_characterOwed"/>).</summary>
    [ThreadStatic]
    private static int t_heldKey;

    /// <summary>Whether the character of a key judged still held is yet to come (Windows makes it from the key-down, as the next key message).</summary>
    [ThreadStatic]
    private static bool t_characterOwed;

    /// <summary>
    /// The virtual key of the last key-down the thread took when that key-down came to a text, marked or not, and is
    /// one judged by its time (<see cref="HeldKeyRun.Judged"/>): a key-down NVDA may have sent on, whose key-up may be
    /// NVDA's too, sent while the key is still held (<see cref="UpMayBeResent"/>). NVDA's first key-down sent on after
    /// one it let through (the list's Enter that opened a form) may carry bit 30, since Windows still reads the key
    /// down, and its key-up is NVDA's all the same (the second reader's finding of 2026-12-22). 0 when the last
    /// key-down was any other.
    /// </summary>
    [ThreadStatic]
    private static int t_resentKey;

    /// <summary>
    /// Whether a key-up of <paramref name="key"/> taken now may be NVDA's, sent while the key is still held, and so is
    /// no sign that the key was let go: the last key-down the thread took was of that key, in a text, marked or not,
    /// and a key judged by its time. NVDA's own key-up comes 2 to 17 ms after its key-down there (measured 2026-12-22),
    /// and neither the message, the keyboard's state nor Raw Input tells it from the real one; a key whose last
    /// key-down went to a list, a button or a menu sends a real key-up. For the notices' hold until the keys are let
    /// go (<see cref="OverlayPanel"/>).
    /// </summary>
    internal static bool UpMayBeResent(Keys key) => t_resentKey != 0 && t_resentKey == (int)(key & Keys.KeyCode);

    /// <summary>
    /// The time after a key-up that may be NVDA's (<see cref="UpMayBeResent"/>) before the key counts as let go, with
    /// Windows' repeat delay as it is set now (<see cref="SystemInformation.KeyboardDelay"/>, read from Windows each
    /// time): <see cref="HeldKeyRun.WindowMs"/>, 1 s on the maintainer's computer.
    /// </summary>
    internal static int LetGoAfterMs => HeldKeyRun.WindowMs(RepeatDelayMs);

    /// <summary>Windows' repeat delay as it is set now, in milliseconds (<see cref="HeldKeyRun.RepeatDelayMs"/>).</summary>
    private static int RepeatDelayMs => HeldKeyRun.RepeatDelayMs(SystemInformation.KeyboardDelay);

    /// <summary>
    /// Every key message the thread takes, from its first message filter (<see cref="MessageCount"/>), so that a key
    /// a menu, a list or a later filter takes is the key before as well. The message's own time, which Windows set
    /// when the key came: the clock at this moment would stretch the gap by whatever kept the thread busy, and NVDA's
    /// re-sent presses, a few tens of milliseconds apart, would read as a second apart after a slow repaint.
    /// </summary>
    public static void Take(in Message message)
    {
        if (message.Msg is >= User32.WM_KEYDOWN and <= 0x0109)
        {
            Note(message, User32.GetMessageTime(), RepeatDelayMs);
        }
    }

    /// <summary>
    /// A key message taken at <paramref name="time"/> (the message's own, in milliseconds), with Windows' repeat delay
    /// <paramref name="repeatDelayMs"/>: a key-down of Enter, Backspace or Delete (<see cref="HeldKeyRun.IsRunKey"/>),
    /// with any modifier and whether marked or not, continues or starts the run, and one that follows the run is noted
    /// with its character still to come; its key-up is the time the next key-down is judged from; the key-down of any
    /// other key, a modifier's too, and a character the run's key does not type (the window scripts' typing and a
    /// program's text come as characters with no key-down of their own) end the run. A run that ends, or a fresh press,
    /// stops a window's wait to speak for the run before it (<see cref="RepeatTaken"/>). Every key-down also says
    /// whether a key-up of its key may be NVDA's (<see cref="t_resentKey"/>). The tests hand the time and the delay in.
    /// </summary>
    internal static void Note(in Message message, int time, int repeatDelayMs)
    {
        var run = t_run ??= new HeldKeyRun();
        var waiting = run.Waiting;
        var key = (int)(message.WParam.ToInt64() & 0xFFFF);
        if (message.Msg is User32.WM_KEYDOWN or WM_SYSKEYDOWN)
        {
            if (HeldKeyRun.IsRunKey(key))
            {
                var held = run.Down(key, time, repeatDelayMs);
                Held(held ? message.HWnd : 0, key, characterOwed: held);
            }
            else
            {
                run.OtherKey();
                Held(0, 0, false);
            }

            t_resentKey = message.Msg == User32.WM_KEYDOWN && JudgedNow(key)
                && Control.FromChildHandle(message.HWnd) is TextBoxBase ? key : 0;
        }
        else if (message.Msg is WM_KEYUP or WM_SYSKEYUP)
        {
            run.Up(key, time);
        }
        else if (message.Msg == WM_CHAR)
        {
            if (t_characterOwed && HeldKeyRun.Types(t_heldKey, key))
            {
                Held(message.HWnd, t_heldKey, false);
            }
            else if (!run.TypedByKey(key))
            {
                run.OtherKey();
                Held(0, 0, false);
            }
        }

        if (waiting && !run.Waiting)
        {
            StopWaiting();
        }
    }

    /// <summary>The message taken now is a key still held, <paramref name="key"/>, for <paramref name="window"/> (0: none is); <paramref name="characterOwed"/> when its character is yet to come.</summary>
    private static void Held(nint window, int key, bool characterOwed)
    {
        t_heldMessage = MessageCount.Taken;
        t_heldWindow = window;
        t_heldKey = key;
        t_characterOwed = characterOwed;
    }

    /// <summary>
    /// A fresh press of an answering key that a hold took is heard: the refusal raised at the door, whose sound is the
    /// kind's own (bundle rule 13; no words, which would cut off NVDA's reading of the question that has just come).
    /// Each press, with no limit: a key that did nothing is never silence.
    /// </summary>
    public static void HeldBack() => EventDoor.Raise(EventKind.Refused);
}
