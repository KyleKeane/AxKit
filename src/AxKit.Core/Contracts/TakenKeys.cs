namespace AxKit.Core.Contracts;

/// <summary>
/// The chords axKit never uses: those that Windows, NVDA or Magnifier take before a window sees them, and those kept
/// free for the user. Keys of Windows that axKit uses for what Windows means by them (Alt+F4, F10, Shift+F10) are not
/// here. NVDA's own key cannot be written as a chord at all.
/// </summary>
public static class TakenKeys
{
    /// <summary>Alt+F2 to Alt+F12 but for Alt+F4: without a use until the maintainer asks for one (docs/axKit/apps-of-7.md).</summary>
    public static readonly IReadOnlyList<Chord> KeptFree =
    [
        Chord.Alt(KeyName.F2), Chord.Alt(KeyName.F3), Chord.Alt(KeyName.F5), Chord.Alt(KeyName.F6), Chord.Alt(KeyName.F7),
        Chord.Alt(KeyName.F8), Chord.Alt(KeyName.F9), Chord.Alt(KeyName.F10), Chord.Alt(KeyName.F11), Chord.Alt(KeyName.F12),
    ];

    /// <summary>
    /// Whether a chord is kept free: one of <see cref="KeptFree"/>, or Alt with a number or a symbol, which the maintainer
    /// gives a use later (2027-01-01). Shift held beside Alt changes nothing of that (the assistant's).
    /// </summary>
    public static bool IsKeptFree(Chord chord) => KeptFree.Contains(chord)
        || (chord.Held.HasFlag(HeldKeys.Alt) && chord.Key is (>= KeyName.Digit0 and <= KeyName.Digit9) or (>= KeyName.Plus and <= KeyName.Backslash));

    /// <summary>The chords Windows acts on itself.</summary>
    private static readonly IReadOnlyList<Chord> Windows =
    [
        Chord.Alt(KeyName.Tab), Chord.AltShift(KeyName.Tab), Chord.Alt(KeyName.Escape), Chord.Alt(KeyName.Space),
        Chord.Control(KeyName.Escape), Chord.ControlShift(KeyName.Escape),
    ];

    /// <summary>
    /// Who takes a chord, in words, or null where a window gets it. Every chord with Control and Alt is taken: Magnifier
    /// has H, K, L, M and Space, NVDA the arrows and other keys for tables, and on many keyboards the two are AltGr.
    /// </summary>
    public static string? By(Chord chord)
    {
        if (chord.Held.HasFlag(HeldKeys.Control | HeldKeys.Alt))
        {
            return "Magnifier, NVDA or the keyboard's AltGr";
        }

        return Windows.Contains(chord) ? "Windows" : null;
    }
}
