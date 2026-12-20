namespace AxKit.Core;

/// <summary>
/// Whether keys came as a quick run (docs/axKit/SPEC.md AX-7.14): keys pressed no more than <see cref="GapMs"/>
/// apart, by their own message times (Windows' clock when each was pressed, so a window that was held up still
/// sees how fast they came). A screen reader is still saying, or still asking about, a row passed in such a run,
/// and what it says last is not certain; so when a run is over, which is when the same time has passed without a
/// key, the list says the row it rests on itself, once (<c>AxKit.Forms/RestingRow</c>; the maintainer's choice of
/// 2026-12-17, "Say the row when keys stop"). One number serves both: a shorter pause than the gap would let the row
/// be said between two keys of one run. Pure; <c>KeyRunTests</c>.
/// </summary>
public sealed class KeyRun
{
    /// <summary>
    /// The longest time between two keys of one run, and the pause after the last key that ends it, in milliseconds.
    /// Quick taps are about 120 ms apart and a held arrow repeats every 30 ms; a person who listens to each row
    /// before the next key takes 300 ms and more.
    /// </summary>
    public const int GapMs = 200;

    private bool _any;
    private int _last;

    /// <summary>Whether a run of two keys or more is under way or has just ended, until <see cref="Over"/> is called or a key comes that is no part of it.</summary>
    public bool Ran { get; private set; }

    /// <summary>
    /// A key pressed at <paramref name="pressed"/> (milliseconds since Windows started, which wrap after 49 days; the
    /// difference is taken unchecked). A key no more than <see cref="GapMs"/> after the one before makes a run or
    /// goes on with it; a later key starts afresh, so that a run nothing answered (its last key moved no row, and
    /// no pause was counted) is not carried to a single key pressed long after, whose row would then be said twice.
    /// </summary>
    public void Key(int pressed)
    {
        Ran = _any && unchecked(pressed - _last) is >= 0 and <= GapMs;
        _any = true;
        _last = pressed;
    }

    /// <summary>
    /// Whether a virtual key is a modifier (Shift, Ctrl, Alt or the Windows key, the one of either side): pressed
    /// before the key it changes and repeated by the keyboard while it is held, it is no key of a run, so that
    /// Shift+Down is one key (found by the pass with NVDA of 2026-12-18, whose keys are real ones: each Shift+Down
    /// was a run of two, and its row was said twice).
    /// </summary>
    public static bool IsModifier(int key) => key is 0x10 or 0x11 or 0x12 or 0x5B or 0x5C or (>= 0xA0 and <= 0xA5);

    /// <summary>
    /// Whether the pause that ends a run was held up: counted from <paramref name="started"/> and found over at
    /// <paramref name="now"/> (milliseconds since Windows started; the difference is taken unchecked), it took longer
    /// than the gap and <see cref="KeyWait.FreeMs"/>, the longest wait that is no hold. The window's thread was then
    /// not free to count it, and a key pressed meanwhile can still be on its way: a screen reader that waits for a
    /// window holds the next key back until the window answers. Such a pause says nothing of whether the keys have
    /// stopped, and is counted once more (<c>AxKit.Forms/RestingRow</c>).
    /// </summary>
    public static bool PauseHeld(int started, int now) => unchecked(now - started) > GapMs + KeyWait.FreeMs;

    /// <summary>The run was answered (its resting row said) or given up: the next key starts afresh, and is no run with the last one.</summary>
    public void Over()
    {
        Ran = false;
        _any = false;
    }
}
