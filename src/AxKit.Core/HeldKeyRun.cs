namespace AxKit.Core;

/// <summary>
/// Whether a key-down is the same key still held, told by its time alone (docs/axKit/SPEC.md AX-6.4, "A repeat never
/// answers"): in an editable text NVDA takes Enter, Backspace and Delete (with the arrows and the other caret keys) and
/// sends each repeat on as a new press and release, with nothing that marks it a repeat
/// (<c>AxKit.Forms/notes/gotchas.md</c>), so a key held down there arrives as twenty-five to thirty fresh presses a
/// second. The one rule: a key-down of the same key that comes within a second, or within Windows' repeat delay and
/// <see cref="MarginMs"/> when that is longer (<see cref="WindowMs"/>), of that key's last key-down or key-up, with no
/// other key between, is a repeat. Each is judged against the one before, acted on or not, so a key held for ten seconds is one run to its
/// end, and the key acts again once that time has passed since its last key-down or key-up. Another key pressed
/// between, or a character typed between that the key does not type, ends the run (<see cref="OtherKey"/>): a held
/// key makes nothing but its own presses and characters, so the key after anything else is a press of its own
/// ("2, Enter, 3, Enter" typed fast, "y, Enter" after a command's Enter). The window's thread notes every such key it
/// takes, and asks only for one that reaches a text (<c>AxKit.Forms/AnswerKeys</c>); which keys are judged is
/// <see cref="Judged"/>.
///
/// NVDA cancels its own speech at every key press, a re-sent one included, so the words the run's first Enter
/// brought are cut off while the key is held. Each repeat of Enter a window takes in silence is noted
/// (<see cref="Taken"/>); once the key is let go (<see cref="AfterMs"/> after the last one taken) the window asks
/// <see cref="Ended"/> what is said then (<see cref="AfterHeldEnter"/>). The times are the milliseconds Windows gives
/// each message, which wrap around about every 49.7 days, and <c>Environment.TickCount</c> for words said, the same
/// clock; every gap is read as an unsigned difference, so that it is right across the wrap.
/// </summary>
public sealed class HeldKeyRun
{
    /// <summary>
    /// How long after the last repeat taken the key is taken as let go, and what it cut off is said (decided
    /// 2026-12-15): a held key's repeats come about 33 ms apart and keep putting it off; a quarter of a second after
    /// the last one, or after a single quick second press, the window speaks.
    /// </summary>
    public const int AfterMs = 250;

    /// <summary>
    /// What is added to Windows' repeat delay before a key-down of the same key is a press again, in milliseconds: the
    /// one number of axKit's own in the rule (docs/axKit/SPEC.md AX-6.4). Measured on the maintainer's computer
    /// 2026-12-22 with NVDA running (tools/KeyProbe, his own finger, Windows' repeat delay set to 1, about 500 ms): the
    /// first repeat came 521.5 ms after the press of a held Backspace and 521.5, 520.8 and 522.9 ms after three of
    /// Enter, so the keyboard's first repeat comes some 20 ms later than the setting says, and the message times move
    /// in steps of the system's tick, about 16 ms. The repeats after it came 18.9 to 51.5 ms apart, and each re-sent
    /// key-up 2 to 17 ms after its key-down, far inside the delay. On that computer the delay and the margin make
    /// 600 ms, under the second that <see cref="WindowMs"/> never goes below, so the window there is the second.
    /// </summary>
    public const int MarginMs = 100;

    /// <summary>
    /// Windows' repeat delay in milliseconds from its keyboard setting (<c>SPI_GETKEYBOARDDELAY</c>, 0 to 3 for about
    /// 250 ms to 1 second, a quarter of a second a step); a setting outside that range is read as its nearest end.
    /// </summary>
    public static int RepeatDelayMs(int setting) => (Math.Clamp(setting, 0, 3) + 1) * 250;

    /// <summary>
    /// The time after a key's last key-down or key-up within which its next key-down is a repeat: the larger of a
    /// second (<see cref="KeyHold.DefaultMs"/>, the time an Enter in a text was a repeat within before 2026-12-22, so that a
    /// doubled Enter up to a second apart is still taken once) and Windows' repeat delay with <see cref="MarginMs"/>
    /// (1.1 s at Windows' longest delay, where a keyboard's first repeat comes after the second). One rule; 1 s on the
    /// maintainer's computer.
    /// </summary>
    public static int WindowMs(int repeatDelayMs) => Math.Max(KeyHold.DefaultMs, repeatDelayMs + MarginMs);

    /// <summary>The virtual key of Enter, the main keyboard's and the numeric keypad's alike.</summary>
    private const int Return = 0x0D;

    /// <summary>The virtual key of Backspace.</summary>
    private const int Back = 0x08;

    /// <summary>The virtual key of Delete.</summary>
    private const int Delete = 0x2E;

    /// <summary>
    /// Whether a key-down of <paramref name="key"/> (a virtual key) in a text is judged by its time, with the modifiers
    /// as given: Enter without Ctrl or Alt (Ctrl+Enter and Alt+Enter are commands of their own), Backspace and Delete
    /// without Alt. These are the keys NVDA sends on in a text whose repeat a window asks about: Enter answers, and
    /// Backspace and Delete are refused with words in navigation mode. The arrows and the other caret keys NVDA sends
    /// on too only move, and nothing asks whether they repeat.
    /// </summary>
    public static bool Judged(int key, bool control, bool alt) => key switch
    {
        Return => !control && !alt,
        Back or Delete => !alt,
        _ => false,
    };

    /// <summary>Whether <paramref name="key"/> is one a run is made of (<see cref="Down"/>): Enter, Backspace or Delete, whatever the modifiers; with a modifier it is the key before for the one after it, though not itself judged.</summary>
    public static bool IsRunKey(int key) => key is Return or Back or Delete;

    /// <summary>Whether <paramref name="character"/> is one that <paramref name="key"/> types: a carriage return or a line feed (with Ctrl) for Enter, a backspace or a delete (with Ctrl) for Backspace.</summary>
    public static bool Types(int key, int character) => key switch
    {
        Return => character is 13 or 10,
        Back => character is 8 or 127,
        _ => false,
    };

    /// <summary>The virtual key of the run.</summary>
    private int _key;

    /// <summary>The time of the run's first key-down, the one that acted.</summary>
    private int _first;

    /// <summary>The time of the run's key's last key-down or key-up, while a run goes on.</summary>
    private int _last;

    /// <summary>Whether a key-down was noted with no other key after it (<see cref="_key"/> and <see cref="_last"/> hold it).</summary>
    private bool _running;

    /// <summary>The time of the last repeat a window took in silence (<see cref="Taken"/>).</summary>
    private int _taken;

    /// <summary>Whether a repeat of this run was taken in silence and the run's end has not been answered for yet (<see cref="Ended"/>).</summary>
    public bool Waiting { get; private set; }

    /// <summary>
    /// A key-down of <paramref name="key"/> at <paramref name="time"/>, with Windows' repeat delay as it is now:
    /// true when it follows the run (the same key, within <see cref="WindowMs"/> of its last key-down or key-up: the key
    /// still held), false when it is a press of its own and starts a run.
    /// </summary>
    public bool Down(int key, int time, int repeatDelayMs)
    {
        var follows = _running && key == _key && Within(_last, time, repeatDelayMs);
        if (!follows)
        {
            _first = time;
            Waiting = false;
        }

        _key = key;
        _last = time;
        _running = true;
        return follows;
    }

    /// <summary>A key-up of <paramref name="key"/> at <paramref name="time"/>: when it is the run's key, the time the next key-down is judged from. Any other key-up changes nothing.</summary>
    public void Up(int key, int time)
    {
        if (_running && key == _key)
        {
            _last = time;
        }
    }

    /// <summary>Whether <paramref name="character"/> is one the run's key types, which ends nothing (its own character, or a line break after Enter).</summary>
    public bool TypedByKey(int character) => _running && Types(_key, character);

    /// <summary>Another key pressed, or a character typed that the run's key does not type: the key before is no longer the key held, and nothing is said for the run.</summary>
    public void OtherKey()
    {
        _running = false;
        Waiting = false;
    }

    /// <summary>The key-down judged last (<see cref="Down"/> said true) was taken in silence where it reached: the run's end is to be answered for.</summary>
    public void Taken()
    {
        _taken = _last;
        Waiting = true;
    }

    /// <summary>
    /// The key is taken as let go: what the window says now, from <paramref name="now"/> (the clock of the message
    /// times), when it last gave words to the screen reader (<paramref name="saidAt"/>, null for never) and whether a
    /// notice shows. Words given after the run's first key-down and no later than the last repeat taken were cut off by
    /// that repeat: said again. Words given after it were heard: nothing. No words since the run began: a notice reads
    /// its text, and anywhere else the refused sound, so that a quick second press on something that says nothing is
    /// still not taken in silence. Once for a run: <see cref="AfterHeldEnter.Nothing"/> when no repeat waits.
    /// </summary>
    public AfterHeldEnter Ended(int now, int? saidAt, bool noticeShows)
    {
        if (!Waiting)
        {
            return AfterHeldEnter.Nothing;
        }

        Waiting = false;
        // Each time as its distance from the run's first key-down: a time before it reads as weeks later, after now.
        var taken = Since(_first, _taken);
        var said = saidAt is { } at ? Since(_first, at) : uint.MaxValue;
        return said <= taken ? AfterHeldEnter.SayAgain
            : said <= Since(_first, now) ? AfterHeldEnter.Nothing
            : noticeShows ? AfterHeldEnter.ReadNotice
            : AfterHeldEnter.Refused;
    }

    /// <summary>
    /// Whether <paramref name="now"/> is within <see cref="WindowMs"/> after <paramref name="before"/>, both message
    /// times in milliseconds, at the repeat delay given. The difference is taken as an unsigned number, so that it is
    /// right across the wrap of the count; a time before the one noted reads as a gap of weeks, never as close.
    /// </summary>
    public static bool Within(int before, int now, int repeatDelayMs) => Since(before, now) < (uint)WindowMs(repeatDelayMs);

    /// <summary>The milliseconds from <paramref name="before"/> to <paramref name="now"/>, read across the wrap.</summary>
    private static uint Since(int before, int now) => unchecked((uint)(now - before));
}

/// <summary>What a window does once an Enter held in a text is let go (<see cref="HeldKeyRun.Ended"/>).</summary>
public enum AfterHeldEnter
{
    /// <summary>Nothing: no repeat was taken, or the words the run brought were said after the last one and heard.</summary>
    Nothing,

    /// <summary>The words the window said last, given to the screen reader during the run and cut off by a repeat: said again, once, words only.</summary>
    SayAgain,

    /// <summary>Nothing said since the run began, and a notice shows: the notice says its text, as its own read-in-full command does.</summary>
    ReadNotice,

    /// <summary>Nothing said since the run began, and no notice: the refused sound, once.</summary>
    Refused,
}
