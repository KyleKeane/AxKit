namespace AxKit.Core;

/// <summary>
/// Whether a key waited for its window (docs/axKit/SPEC.md AX-7.14): the time between the key's own message time
/// (Windows' clock when it was pressed) and the same clock when the window handles it. A window that takes its keys at
/// once shows 0 to 16 ms here, one tick of Windows' clock; a window whose thread was held up (a long text laid out, a
/// busy computer) shows the length of the hold. A screen reader asks the window about the row it reads, so while the
/// window is held up it reads late, and what it says last after such keys is not certain: the list then says its
/// resting row itself (<c>AxKit.Forms/RestingRow</c>). Pure; <c>KeyWaitTests</c>.
/// </summary>
public static class KeyWait
{
    /// <summary>
    /// The longest wait that is no hold, in milliseconds: the 30 ms between the repeats of a held arrow key and one
    /// tick of Windows' clock, 16 ms, rounded up. NVDA takes a row's focus 26 to 41 ms after its key (measured on
    /// 2026-12-16), so a key that waited longer was pressed while NVDA could still be asking about a row before it.
    /// </summary>
    public const int FreeMs = 50;

    /// <summary>
    /// Whether the key waited longer than <see cref="FreeMs"/>: <paramref name="pressed"/> is the key message's time
    /// and <paramref name="handled"/> the clock now, both in milliseconds since Windows started, which wrap after 49
    /// days (the difference is taken unchecked, so a wrap between the two is no hold).
    /// </summary>
    public static bool HeldUp(int pressed, int handled) => unchecked(handled - pressed) > FreeMs;
}
