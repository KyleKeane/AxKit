namespace AxKit.Core;

/// <summary>
/// Whether an Enter key-down is the same key still held, told by its time alone (docs/axKit/SPEC.md AX-6.4, "A repeat
/// never answers"): in an editable text NVDA takes Enter and sends it on as a new press and release each time the
/// keyboard repeats it, with nothing that marks it a repeat (<c>AxKit.Forms/notes/gotchas.md</c>), so an Enter held
/// down there arrives as twenty-five to thirty fresh presses a second. An Enter that comes within
/// <see cref="KeyHold.DefaultMs"/> of the Enter before it follows it closely; each is judged against the one before,
/// acted on or not, so a key held for ten seconds is one run to its end, and Enter acts again once a second has passed
/// since the last one. Another key pressed between, or a character typed between that is no line break, ends the run
/// (<see cref="OtherKey"/>): a held Enter makes nothing but Enters and their carriage returns, so an Enter after
/// anything else is a press of its own ("2, Enter, 3, Enter" typed fast, "y, Enter" after a command's Enter). The
/// window's thread notes every Enter it takes, and asks only for one that reaches a text
/// (<c>AxKit.Forms/AnswerKeys</c>). The times are the milliseconds Windows gives each message, which wrap around
/// about every 49.7 days; the gap is read across the wrap.
/// </summary>
public sealed class EnterRun
{
    /// <summary>
    /// An Enter taken as held that comes this soon after the Enter before it is silent; one that comes later is heard
    /// as a refused key (decided 2026-12-15). A person's second Enter, which no finger presses sooner than this after
    /// the first, must never be swallowed in silence; a held key's repeats, about 30 a second, must not make thirty
    /// sounds a second. The first repeat of a held key comes after the keyboard's delay, and makes the sound once.
    /// </summary>
    public const int StormMs = 100;

    /// <summary>The time of the Enter before, while a run goes on.</summary>
    private int _last;

    /// <summary>Whether an Enter was noted with no other key after it (<see cref="_last"/> holds its time).</summary>
    private bool _running;

    /// <summary>An Enter key-down at <paramref name="time"/>, judged against the Enter before it, which it is for the next.</summary>
    public EnterHeld Enter(int time)
    {
        var held = !_running ? EnterHeld.No
            : !Follows(_last, time) ? EnterHeld.No
            : Heard(_last, time) ? EnterHeld.Heard
            : EnterHeld.Silent;
        _last = time;
        _running = true;
        return held;
    }

    /// <summary>Another key pressed, or a character typed that is no line break: the Enter before is no longer the key held.</summary>
    public void OtherKey() => _running = false;

    /// <summary>
    /// Whether <paramref name="now"/> is under a second after <paramref name="before"/>, both message times in
    /// milliseconds. The difference is taken as an unsigned number, so that it is right across the wrap of the
    /// count; a time before the one noted reads as a gap of weeks, never as close.
    /// </summary>
    public static bool Follows(int before, int now) => unchecked((uint)(now - before)) < KeyHold.DefaultMs;

    /// <summary>Whether an Enter taken as held at <paramref name="now"/> is heard: <see cref="StormMs"/> or more after the one before.</summary>
    public static bool Heard(int before, int now) => unchecked((uint)(now - before)) >= StormMs;
}

/// <summary>What <see cref="EnterRun.Enter"/> says of an Enter key-down.</summary>
public enum EnterHeld
{
    /// <summary>A press of its own: the first of a run, a second or more after the one before, or after another key.</summary>
    No,

    /// <summary>The key still held, under <see cref="EnterRun.StormMs"/> after the one before: taken in silence.</summary>
    Silent,

    /// <summary>The key still held, or pressed again within the second: taken, and heard as a refused key.</summary>
    Heard,
}
