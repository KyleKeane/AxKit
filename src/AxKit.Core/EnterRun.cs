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
/// (<c>AxKit.Forms/AnswerKeys</c>).
///
/// NVDA cancels its own speech at every key press, a re-sent Enter included, so the words the run's first Enter
/// brought are cut off while the key is held. Each repeat a window takes in silence is noted (<see cref="Taken"/>);
/// once the key is let go (<see cref="AfterMs"/> after the last one taken) the window asks <see cref="Ended"/> what is
/// said then (<see cref="AfterHeldEnter"/>). The times are the milliseconds Windows gives each message, which wrap
/// around about every 49.7 days, and <c>Environment.TickCount</c> for words said, the same clock; every gap is read
/// as an unsigned difference, so that it is right across the wrap.
/// </summary>
public sealed class EnterRun
{
    /// <summary>
    /// How long after the last repeat taken the key is taken as let go, and what it cut off is said (decided
    /// 2026-12-15): a held key's repeats come about 33 ms apart and keep putting it off; a quarter of a second after
    /// the last one, or after a single quick second press, the window speaks.
    /// </summary>
    public const int AfterMs = 250;

    /// <summary>The time of the run's first Enter, the one that acted.</summary>
    private int _first;

    /// <summary>The time of the Enter before, while a run goes on.</summary>
    private int _last;

    /// <summary>Whether an Enter was noted with no other key after it (<see cref="_last"/> holds its time).</summary>
    private bool _running;

    /// <summary>The time of the last repeat a window took in silence (<see cref="Taken"/>).</summary>
    private int _taken;

    /// <summary>Whether a repeat of this run was taken in silence and the run's end has not been answered for yet (<see cref="Ended"/>).</summary>
    public bool Waiting { get; private set; }

    /// <summary>
    /// An Enter key-down at <paramref name="time"/>, judged against the Enter before it, which it is for the next:
    /// true when it follows the run (the key still held), false when it is a press of its own and starts a run.
    /// </summary>
    public bool Enter(int time)
    {
        var follows = _running && Follows(_last, time);
        if (!follows)
        {
            _first = time;
            Waiting = false;
        }

        _last = time;
        _running = true;
        return follows;
    }

    /// <summary>Another key pressed, or a character typed that is no line break: the Enter before is no longer the key held, and nothing is said for the run.</summary>
    public void OtherKey()
    {
        _running = false;
        Waiting = false;
    }

    /// <summary>The Enter judged last (<see cref="Enter"/> said true) was taken in silence where it reached: the run's end is to be answered for.</summary>
    public void Taken()
    {
        _taken = _last;
        Waiting = true;
    }

    /// <summary>
    /// The key is taken as let go: what the window says now, from <paramref name="now"/> (the clock of the message
    /// times), when it last gave words to the screen reader (<paramref name="saidAt"/>, null for never) and whether a
    /// notice shows. Words given after the run's first Enter and no later than the last repeat taken were cut off by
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
        // Each time as its distance from the run's first Enter: a time before it reads as weeks later, after now.
        var taken = Since(_first, _taken);
        var said = saidAt is { } at ? Since(_first, at) : uint.MaxValue;
        return said <= taken ? AfterHeldEnter.SayAgain
            : said <= Since(_first, now) ? AfterHeldEnter.Nothing
            : noticeShows ? AfterHeldEnter.ReadNotice
            : AfterHeldEnter.Refused;
    }

    /// <summary>
    /// Whether <paramref name="now"/> is under a second after <paramref name="before"/>, both message times in
    /// milliseconds. The difference is taken as an unsigned number, so that it is right across the wrap of the
    /// count; a time before the one noted reads as a gap of weeks, never as close.
    /// </summary>
    public static bool Follows(int before, int now) => Since(before, now) < KeyHold.DefaultMs;

    /// <summary>The milliseconds from <paramref name="before"/> to <paramref name="now"/>, read across the wrap.</summary>
    private static uint Since(int before, int now) => unchecked((uint)(now - before));
}

/// <summary>What a window does once an Enter held in a text is let go (<see cref="EnterRun.Ended"/>).</summary>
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
