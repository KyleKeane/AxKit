using AxKit.Core;
using AxKit.Core.Events;

namespace AxKit.Forms;

/// <summary>
/// What the question area (<see cref="ControlArea"/>), the notices (<see cref="OverlayPanel"/>) and the field a
/// question gives the focus back to (<see cref="ConversationForm"/>) share about a key that answers
/// (docs/axKit/SPEC.md AX-6.4), beside the hold itself (<see cref="AxKit.Core.KeyHold"/>): how a repeat is told from
/// a press, and how a key the hold took is heard.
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

    /// <summary>The character Enter types.</summary>
    private const int CarriageReturn = 13;

    /// <summary>
    /// Whether a key message is the repeat of a key held down, and no press: Windows sends key-down again and again
    /// while a key stays down, each with the bit that says the key was down before, and the character such a message
    /// types carries the bit too. A repeat of a key that answers never answers a question or a notice, held or not:
    /// the first press answered what the user heard, and a key still down a moment later would answer what came in
    /// its place. With Alt down the message is a system key's, which is read the same way (a button's letter).
    /// In a text, NVDA takes a held Enter and sends it on as a fresh press and release each time, without the bit
    /// (measured 2026-12-15; notes/gotchas.md): there an Enter, plain or with Shift, that comes within a second of
    /// the Enter before it with no other key or typed character between is the same key still held (<see cref="EnterRun"/>), and so
    /// is the character it types. A query only: where such a repeat is taken, <see cref="RepeatIsHeard"/> says
    /// whether it makes the refused sound.
    /// </summary>
    public static bool IsRepeat(in Message message) =>
        message.Msg is User32.WM_KEYDOWN or WM_SYSKEYDOWN or WM_CHAR
        && ((message.LParam.ToInt64() & WasDown) != 0 || HeldEnterInText(message));

    /// <summary>
    /// Whether <paramref name="message"/> is the very message <see cref="Note"/> judged an Enter still held (its number
    /// among those the thread took, and its window), an Enter key-down without Ctrl or Alt or its carriage return, and
    /// its window a text. NVDA sends no other key that answers on in this way (only Enter and the numeric keypad's,
    /// never with Ctrl, Shift or Alt; in a text it does the same with the arrows, Backspace and Delete, which answer
    /// nothing) and none outside a text, so nothing else is judged by time.
    /// </summary>
    private static bool HeldEnterInText(in Message message) =>
        t_heldWindow != 0 && t_heldWindow == message.HWnd && t_heldMessage == MessageCount.Taken
        && (message.Msg == User32.WM_KEYDOWN && (message.WParam.ToInt64() & 0xFFFF) == VK_RETURN && (Control.ModifierKeys & (Keys.Control | Keys.Alt)) == Keys.None
            || message.Msg == WM_CHAR && (message.WParam.ToInt64() & 0xFFFF) == CarriageReturn)
        && Control.FromChildHandle(message.HWnd) is TextBoxBase;

    /// <summary>
    /// Asked where a repeat is taken (<see cref="IsRepeat"/> said true, and the key answers nothing): whether the user
    /// is to hear it as a refused key. Only an Enter taken as held by its time alone, with no bit 30, that came
    /// <see cref="EnterRun.StormMs"/> or more after the Enter before it (<see cref="EnterHeld.Heard"/>): a second press
    /// of a person's within the second is never swallowed in silence, and a held key's run makes the sound once, at
    /// its first repeat, not thirty times a second. True once for the key-down message, whichever caller asks first
    /// and however many ask; never for a marked repeat nor for the character that follows. The caller makes the sound
    /// with its own heard action (<see cref="HeldBack"/> in the windows, a count in the tests).
    /// </summary>
    public static bool RepeatIsHeard(in Message message)
    {
        if (!t_soundOwed || !HeldEnterInText(message) || message.Msg != User32.WM_KEYDOWN)
        {
            return false;
        }

        t_soundOwed = false;
        return true;
    }

    /// <summary>Whether the Enter key-down judged held now (<see cref="t_heldMessage"/>) is still to be heard (<see cref="RepeatIsHeard"/>).</summary>
    [ThreadStatic]
    private static bool t_soundOwed;

    /// <summary>The run of Enters on this thread: when the Enter before came.</summary>
    [ThreadStatic]
    private static EnterRun? t_run;

    /// <summary>The number (<see cref="MessageCount.Taken"/>) of the message judged an Enter still held, the key-down or its character.</summary>
    [ThreadStatic]
    private static long t_heldMessage;

    /// <summary>The window that message went to; 0 while no message is so judged.</summary>
    [ThreadStatic]
    private static nint t_heldWindow;

    /// <summary>Whether the character of an Enter judged still held is yet to come (Windows makes it from the key-down, as the next key message).</summary>
    [ThreadStatic]
    private static bool t_characterOwed;

    /// <summary>
    /// Every key message the thread takes, from its first message filter (<see cref="MessageCount"/>), so that an Enter
    /// a menu, a list or a later filter takes is the Enter before as well. The message's own time, which Windows set
    /// when the key came: the clock at this moment would stretch the gap by whatever kept the thread busy, and NVDA's
    /// re-sent presses, a few tens of milliseconds apart, would read as a second apart after a slow repaint.
    /// </summary>
    public static void Take(in Message message)
    {
        if (message.Msg is >= User32.WM_KEYDOWN and <= 0x0109)
        {
            Note(message, User32.GetMessageTime());
        }
    }

    /// <summary>
    /// A key message taken at <paramref name="time"/> (the message's own, in milliseconds): an Enter key-down, with
    /// any modifier and whether marked or not, continues or starts the run, and one that follows the Enter before it
    /// closely is noted with its character still to come (and its sound owed when it is heard and unmarked); the
    /// key-down of any other key, a modifier's too, and a character that is no line break (the window scripts' typing
    /// and a program's text come as characters with no key-down of their own) end the run. Key ups change nothing.
    /// The tests hand the time in.
    /// </summary>
    internal static void Note(in Message message, int time)
    {
        var run = t_run ??= new EnterRun();
        var key = (int)(message.WParam.ToInt64() & 0xFFFF);
        if (message.Msg is User32.WM_KEYDOWN or WM_SYSKEYDOWN)
        {
            if (key == VK_RETURN)
            {
                var held = run.Enter(time);
                var marked = (message.LParam.ToInt64() & WasDown) != 0;
                Held(held == EnterHeld.No ? 0 : message.HWnd, characterOwed: held != EnterHeld.No, soundOwed: held == EnterHeld.Heard && !marked);
            }
            else
            {
                run.OtherKey();
                Held(0, false, false);
            }
        }
        else if (message.Msg == WM_CHAR)
        {
            if (key == CarriageReturn && t_characterOwed)
            {
                Held(message.HWnd, false, false);
            }
            else if (key is not (CarriageReturn or LineFeed))
            {
                run.OtherKey();
                Held(0, false, false);
            }
        }
    }

    /// <summary>The character Ctrl+Enter types; like the carriage return, no character typed between two Enters.</summary>
    private const int LineFeed = 10;

    /// <summary>The message taken now is an Enter still held, for <paramref name="window"/> (0: none is); <paramref name="characterOwed"/> when its character is yet to come, <paramref name="soundOwed"/> when it is to be heard.</summary>
    private static void Held(nint window, bool characterOwed, bool soundOwed)
    {
        t_heldMessage = MessageCount.Taken;
        t_heldWindow = window;
        t_characterOwed = characterOwed;
        t_soundOwed = soundOwed;
    }

    /// <summary>
    /// A fresh press of an answering key that a hold took is heard: the refusal raised at the door, whose sound is the
    /// kind's own (bundle rule 13; no words, which would cut off NVDA's reading of the question that has just come).
    /// Each press, with no limit: a key that did nothing is never silence.
    /// </summary>
    public static void HeldBack() => EventDoor.Raise(EventKind.Refused);
}
